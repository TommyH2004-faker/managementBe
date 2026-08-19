using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ResetPassword;

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, Result>
{
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public ResetPasswordCommandHandler(
        IPasswordResetTokenRepository passwordResetTokenRepository,
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        // 1. Tìm token reset mật khẩu
        var resetToken = await _passwordResetTokenRepository.GetByTokenHashAsync(request.Token, cancellationToken);
        if (resetToken is null)
        {
            return Result.Failure(new Error("Auth.ResetTokenInvalid", "Password reset token is invalid."));
        }

        // 2. Sử dụng token (kiểm tra xem đã sử dụng hay hết hạn chưa)
        var useResult = resetToken.Use();
        if (useResult.IsFailure)
        {
            return Result.Failure(new Error("Auth.ResetTokenExpiredOrUsed", "Password reset token is already used or has expired."));
        }

        // 3. Tìm user tương ứng
        var user = await _userRepository.GetByIdAsync(resetToken.UserId, cancellationToken);
        if (user is null)
        {
            return Result.Failure(new Error("User.NotFound", "User associated with this token was not found."));
        }

        // 4. Hash mật khẩu mới và đóng gói thành PasswordCredential Value Object
        var hashedPassword = _passwordHasher.Hash(request.NewPassword);
        var passwordCredential = PasswordCredential.Create(hashedPassword, "PBKDF2-SHA256");

        // 5. Thay đổi mật khẩu thông qua Domain Entity (User)
        var changePasswordResult = user.ChangePassword(passwordCredential);
        if (changePasswordResult.IsFailure)
        {
            return Result.Failure(changePasswordResult.Error);
        }

        // 6. Cập nhật và lưu thay đổi
        await _userRepository.UpdateAsync(user, cancellationToken);
        await _passwordResetTokenRepository.UpdateAsync(resetToken, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
