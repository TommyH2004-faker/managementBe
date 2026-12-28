using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.DeleteUser;

public sealed class SoftDeleteUserCommandHandler
    : IRequestHandler<SoftDeleteUserCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public SoftDeleteUserCommandHandler(
        IUserRepository userRepository,
        IUserSessionRepository userSessionRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _userRepository = userRepository;
        _userSessionRepository = userSessionRepository;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(
        SoftDeleteUserCommand request,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var actor = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
            actorUserId,
            cancellationToken);

        if (actor is null ||
            actor.Status != UserStatus.Active ||
            !UserAccessRules.HasPermission(actor, PermissionConstants.User.Delete))
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        if (actor.Id == user.Id)
        {
            return Result.Failure(new Error(
                "User.CannotDeleteSelf",
                "Bạn không thể tự xóa tài khoản của chính mình.",
                ErrorType.Forbidden));
        }

        var actorIsSuperAdmin = UserAccessRules.IsSuperAdmin(actor);
        var targetIsSuperAdmin = UserAccessRules.IsSuperAdmin(user);

        if (targetIsSuperAdmin && !actorIsSuperAdmin)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        if (targetIsSuperAdmin &&
            user.Status == UserStatus.Active &&
            await _userRepository.CountActiveSuperAdminsAsync(user.Id, cancellationToken) == 0)
        {
            return Result.Failure(new Error(
                "User.LastSuperAdmin",
                "Không thể xóa tài khoản SUPER_ADMIN cuối cùng.",
                ErrorType.Forbidden));
        }

        var oldStatus = (int)user.Status;
        var markResult = user.MarkAsDeleted();
        if (markResult.IsFailure)
        {
            return markResult;
        }

        if (user.EmployeeProfile is not null)
        {
            user.EmployeeProfile.SetActive(false);
        }

        await _audit.RecordAsync(
            AuditModule.Security,
            AuditEntityType.User,
            user.Id,
            AuditAction.Delete,
            $"Xóa mềm tài khoản '{user.Username.Value}' (chuyển sang trạng thái Đã xóa và thu hồi phiên đăng nhập).",
            oldValues: new
            {
                Username = user.Username.Value,
                Email = user.Email.Value,
                Status = oldStatus
            },
            newValues: new
            {
                Username = user.Username.Value,
                Email = user.Email.Value,
                Status = (int)UserStatus.Deleted
            },
            cancellationToken: cancellationToken);

        await UserAccessRules.RevokeSessionsAsync(
            _userSessionRepository,
            user.Id,
            "Account soft-deleted by administrator",
            cancellationToken);

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
