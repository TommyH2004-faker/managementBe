using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ChangePassword;

public sealed class ChangePasswordCommandHandler
    : IRequestHandler<ChangePasswordCommand, Result>
{
    private readonly IAuditTrail _audit;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUser _currentUser;

    public ChangePasswordCommandHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IAuditTrail audit,
        ICurrentUser currentUser)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<Result> Handle(
        ChangePasswordCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate mật khẩu hiện tại
        if (string.IsNullOrWhiteSpace(
            request.CurrentPassword))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        // 2. Validate mật khẩu mới
        if (string.IsNullOrWhiteSpace(
            request.NewPassword))
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        // 3. Không cho phép mật khẩu mới trùng mật khẩu hiện tại
        if (request.CurrentPassword ==
            request.NewPassword)
        {
            return Result.Failure(
                UserErrors.NewPasswordSameAsCurrent);
        }

        // 4. Lấy UserId từ JWT claim "sub"
        var userId = _currentUser.UserId;
        
        if (userId is null)
        {
            return Result.Failure(
                UserErrors.NotFound);
        }

        // 5. Lấy User
        var user = await _userRepository.GetByIdAsync(
            userId.Value,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(
                UserErrors.NotFound);
        }

        // 6. Kiểm tra mật khẩu hiện tại
        var isCurrentPasswordValid =
            _passwordHasher.Verify(
                request.CurrentPassword,
                user.PasswordHash.Hash);

        if (!isCurrentPasswordValid)
        {
            return Result.Failure(
                UserErrors.InvalidCurrentPassword);
        }

        // 7. Hash mật khẩu mới
        var newPasswordHash =
            _passwordHasher.Hash(
                request.NewPassword);

        // 8. Tạo PasswordCredential mới
        // Change() sẽ tự động đặt:
        // MustChangePassword = false
        var newPasswordCredential =
            user.PasswordHash.Change(
                newPasswordHash, 
                user.PasswordHash.Algorithm);

        // 9. Thực hiện nghiệp vụ Domain
        var changePasswordResult =
            user.ChangePassword(
                newPasswordCredential);

        if (changePasswordResult.IsFailure)
        {
            return changePasswordResult;
        }

        // 10. Update User
        await _userRepository.UpdateAsync(
            user,
            cancellationToken);
        await _audit.RecordAsync(
        AuditModule.Authentication, AuditEntityType.User, user.Id, AuditAction.ChangePassword,
        $"Người dùng '{user.Username.Value}' đổi mật khẩu.",
        cancellationToken: cancellationToken);
        // 11. Save database
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}