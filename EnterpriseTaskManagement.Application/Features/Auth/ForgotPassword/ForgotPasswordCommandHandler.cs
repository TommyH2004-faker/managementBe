using System.Security.Cryptography;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ForgotPassword;

public sealed class ForgotPasswordCommandHandler
    : IRequestHandler<ForgotPasswordCommand, Result>
{
    private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(30);

    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly ITokenFactory _tokenFactory;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;

    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository passwordResetTokenRepository,
        ITokenFactory tokenFactory,
        IUnitOfWork unitOfWork,
        IAuditTrail audit)
    {
        _userRepository = userRepository;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _tokenFactory = tokenFactory;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result> Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate Email
        var emailResult = Email.Create(request.Email);

        if (emailResult.IsFailure)
        {
            return Result.Failure(emailResult.Error);
        }

        // 2. Find user
        var user = await _userRepository.GetByEmailAsync(
            emailResult.Value.Value,
            cancellationToken);

        // Không tiết lộ email có tồn tại hay không; không ghi đè mật khẩu hiện tại khi chưa xác minh qua link email.
        if (user is null || user.IsDeleted)
        {
            return Result.Success();
        }

        // 3. Vô hiệu hóa các token đặt lại mật khẩu còn hiệu lực trước đó của tài khoản
        var activeTokens = await _passwordResetTokenRepository.GetActiveByUserIdAsync(
            user.Id,
            cancellationToken);

        foreach (var oldToken in activeTokens)
        {
            if (oldToken.Use().IsSuccess)
            {
                _passwordResetTokenRepository.Update(oldToken);
            }
        }

        // 4. Tạo token ngẫu nhiên URL-safe và chỉ lưu bản băm SHA-256 vào DB
        var rawResetToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var tokenHash = _tokenFactory.Hash(rawResetToken);

        var resetTokenResult = PasswordResetToken.Create(
            user.Id,
            tokenHash,
            DateTime.UtcNow.Add(ResetTokenLifetime));

        if (resetTokenResult.IsFailure)
        {
            return Result.Failure(resetTokenResult.Error);
        }

        await _passwordResetTokenRepository.AddAsync(
            resetTokenResult.Value,
            cancellationToken);

        // 5. Raise Domain Event gửi email kèm liên kết đặt lại mật khẩu (giữ nguyên PasswordHash hiện tại)
        var result = user.RequestPasswordReset(rawResetToken);

        if (result.IsFailure)
        {
            return result;
        }

        await _audit.RecordAsync(
            AuditModule.Authentication,
            AuditEntityType.User,
            user.Id,
            AuditAction.ResetPassword,
            $"Tạo liên kết đặt lại mật khẩu cho tài khoản '{user.Username.Value}'.",
            affectedUserId: user.Id,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
