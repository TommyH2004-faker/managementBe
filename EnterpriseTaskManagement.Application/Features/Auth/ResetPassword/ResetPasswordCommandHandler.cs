using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ResetPassword;

public sealed class ResetPasswordCommandHandler
    : IRequestHandler<ResetPasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenRepository _passwordResetTokenRepository;
    private readonly ITokenFactory _tokenFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IUserSessionRepository? _userSessionRepository;

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository passwordResetTokenRepository,
        ITokenFactory tokenFactory,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IUserSessionRepository? userSessionRepository = null)
    {
        _userRepository = userRepository;
        _passwordResetTokenRepository = passwordResetTokenRepository;
        _tokenFactory = tokenFactory;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _userSessionRepository = userSessionRepository;
    }

    public async Task<Result> Handle(
        ResetPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
        {
            return Result.Failure(UserErrors.InvalidOrExpiredResetToken);
        }

        if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return Result.Failure(CommonErrors.Validation);
        }

        var user = await _userRepository.GetByEmailAsync(
            emailResult.Value.Value,
            cancellationToken);

        if (user is null || user.IsDeleted)
        {
            return Result.Failure(UserErrors.InvalidOrExpiredResetToken);
        }

        var rawToken = request.Token.Trim();
        var tokenHash = _tokenFactory.Hash(rawToken);
        var resetToken = await _passwordResetTokenRepository.GetByTokenHashAsync(
            tokenHash,
            cancellationToken);

        if (resetToken is null ||
            resetToken.UserId != user.Id ||
            !resetToken.IsAvailable ||
            !_tokenFactory.Verify(rawToken, resetToken.TokenHash))
        {
            return Result.Failure(UserErrors.InvalidOrExpiredResetToken);
        }

        var useResult = resetToken.Use();
        if (useResult.IsFailure)
        {
            return Result.Failure(UserErrors.InvalidOrExpiredResetToken);
        }

        var newPasswordHash = _passwordHasher.Hash(request.NewPassword);
        var newCredential = user.PasswordHash.Change(
            newPasswordHash,
            user.PasswordHash.Algorithm);

        var changeResult = user.ChangePassword(newCredential);
        if (changeResult.IsFailure)
        {
            return changeResult;
        }

        // Đặt lại bộ đếm đăng nhập sai / khóa tạm để người dùng đăng nhập được ngay bằng mật khẩu mới
        user.FailedLoginCount = 0;
        user.IsTemporarilyLocked = false;
        user.LockedUntil = null;

        _passwordResetTokenRepository.Update(resetToken);
        await _userRepository.UpdateAsync(user, cancellationToken);

        if (_userSessionRepository is not null)
        {
            var activeSessions = await _userSessionRepository.GetAllActiveSessionsByUserIdAsync(
                user.Id,
                cancellationToken);

            foreach (var session in activeSessions)
            {
                session.Revoke("Password reset via email link");
                _userSessionRepository.Update(session);
            }
        }

        await _audit.RecordAsync(
            AuditModule.Authentication,
            AuditEntityType.User,
            user.Id,
            AuditAction.ResetPassword,
            $"Người dùng '{user.Username.Value}' đã đặt lại mật khẩu qua liên kết email.",
            affectedUserId: user.Id,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
