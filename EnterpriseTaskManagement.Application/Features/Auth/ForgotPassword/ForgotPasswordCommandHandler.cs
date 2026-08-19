using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ForgotPassword;

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository passwordResetTokenRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        // 1. Tìm user theo Email
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null)
        {
            // Trả về Success để tránh làm lộ việc email có tồn tại hay không (Security Best Practice)
            return Result.Success();
        }

        // 2. Tạo PasswordResetToken ngẫu nhiên
        var token = Guid.NewGuid().ToString("N");
        var expiresAt = DateTime.UtcNow.AddHours(2); // Token hết hạn sau 2 giờ

        var resetTokenResult = PasswordResetToken.Create(
            user.Id,
            token,
            expiresAt);

        if (resetTokenResult.IsFailure)
        {
            return Result.Failure(resetTokenResult.Error);
        }

        var passwordResetToken = resetTokenResult.Value!;

        // 3. Lưu vào repository & commit thay đổi
        await _passwordResetTokenRepository.AddAsync(passwordResetToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
