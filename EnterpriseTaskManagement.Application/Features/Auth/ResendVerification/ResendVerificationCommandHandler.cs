using System.Security.Cryptography;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ResendVerification;

public sealed class ResendVerificationCommandHandler
    : IRequestHandler<ResendVerificationCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IEmailVerificationRepository _emailVerificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ResendVerificationCommandHandler(
        IUserRepository userRepository,
        IEmailVerificationRepository emailVerificationRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _emailVerificationRepository = emailVerificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        ResendVerificationCommand request,
        CancellationToken cancellationToken)
    {
        var input = request.EmailOrUsername?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure(new Error(
                "Auth.VerificationIdentifierRequired",
                "Vui lòng nhập email hoặc tên đăng nhập để gửi lại liên kết xác thực.",
                Domain.Enums.ErrorType.Validation));
        }

        User? user = null;
        var emailResult = Email.Create(input);
        if (emailResult.IsSuccess)
        {
            user = await _userRepository.GetByEmailAsync(emailResult.Value.Value, cancellationToken);
        }
        else
        {
            user = await _userRepository.GetByUsernameAsync(input, cancellationToken);
        }

        // Không tiết lộ tài khoản tồn tại hay chưa; nếu đã xác thực rồi cũng trả Success an toàn
        if (user is null || user.IsDeleted || user.IsEmailVerified)
        {
            return Result.Success();
        }

        // Vô hiệu hóa toàn bộ liên kết kích hoạt cũ chưa dùng để chỉ liên kết mới nhất có hiệu lực
        await _emailVerificationRepository.InvalidatePendingByUserIdAsync(user.Id, cancellationToken);

        var code = await GenerateUniqueVerificationCodeAsync(cancellationToken);
        var verificationResult = EmailVerification.Create(
            user.Id,
            user.Email.Value,
            user.Username.Value,
            code,
            DateTime.UtcNow.AddMinutes(EmailVerification.DefaultExpiryMinutes));

        if (verificationResult.IsFailure)
        {
            return Result.Failure(verificationResult.Error);
        }

        await _emailVerificationRepository.AddAsync(verificationResult.Value!, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<string> GenerateUniqueVerificationCodeAsync(
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var candidate = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
            if (await _emailVerificationRepository.GetByCodeAsync(candidate, cancellationToken) is null)
            {
                return candidate;
            }
        }

        return Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    }
}
