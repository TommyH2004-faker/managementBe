using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.DeleteEmployee;

public sealed class DeleteEmployeeCommandHandler
    : IRequestHandler<DeleteEmployeeCommand, Result>
{
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IUserSessionRepository _userSessionRepository;

    public DeleteEmployeeCommandHandler(
        IEmployeeProfileRepository employeeRepository,
        IUserRepository userRepository,
        IProjectRepository projectRepository,
        IDepartmentRepository departmentRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IUserSessionRepository userSessionRepository)
    {
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _projectRepository = projectRepository;
        _departmentRepository = departmentRepository;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _userSessionRepository = userSessionRepository;
    }

    public async Task<Result> Handle(
        DeleteEmployeeCommand request,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdForUpdateAsync(
            request.EmployeeId,
            cancellationToken);

        if (employee is null)
            return Result.Failure(EmployeeErrors.NotFound);

        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Forbidden);

        var actor = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
            actorUserId,
            cancellationToken);
        if (actor is null ||
            actor.Status != Domain.Enums.IdentityEnum.UserStatus.Active ||
            !UserAccessRules.HasPermission(
                actor,
                PermissionConstants.Employee.Delete))
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var target = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
            employee.UserId,
            cancellationToken);
        if (target is null)
            return Result.Failure(CommonErrors.NotFound);

        if (UserAccessRules.IsSuperAdmin(target))
        {
            if (!UserAccessRules.IsSuperAdmin(actor))
                return Result.Failure(CommonErrors.Forbidden);

            if (await _userRepository.CountActiveSuperAdminsAsync(
                    target.Id,
                    cancellationToken) == 0)
            {
                return Result.Failure(new Error(
                    "User.LastSuperAdmin",
                    "Không thể xóa SUPER_ADMIN cuối cùng.",
                    ErrorType.Forbidden));
            }
        }

        // 1. Kiểm tra xem nhân viên có đang là trưởng phòng không
        var isDepartmentManager = await _departmentRepository.CountAsync(
            d => d.ManagerUserId == employee.UserId,
            cancellationToken) > 0;

        if (isDepartmentManager)
        {
            return Result.Failure(EmployeeErrors.HasManagedDepartments);
        }

        // 2. Kiểm tra xem nhân viên có đang là quản lý dự án không
        var isProjectManager = await _projectRepository.HasProjectsManagedByUserAsync(
            employee.UserId,
            cancellationToken);

        if (isProjectManager)
        {
            return Result.Failure(EmployeeErrors.HasManagedProjects);
        }

        await _audit.RecordAsync(
            AuditModule.HRM, AuditEntityType.Employee, employee.Id, AuditAction.Delete,
            $"Xoá nhân viên '{employee.FullName}' (mã: {employee.EmployeeCode}) và tài khoản liên kết.",
            oldValues: new { employee.Id, employee.UserId, employee.EmployeeCode, employee.FullName, employee.Email, employee.DepartmentId, employee.PositionId },
            cancellationToken: cancellationToken);

        await UserAccessRules.RevokeSessionsAsync(
            _userSessionRepository,
            employee.UserId,
            "Account deleted",
            cancellationToken);

        await _employeeRepository.DeleteAsync(employee, cancellationToken);
        await _userRepository.DeleteAsync(employee.UserId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}