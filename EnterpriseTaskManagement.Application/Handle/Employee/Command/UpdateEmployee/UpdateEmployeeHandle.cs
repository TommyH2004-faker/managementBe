using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateEmployee;

public sealed class UpdateEmployeeCommandHandler
    : IRequestHandler<UpdateEmployeeCommand, Result>
{
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly IAuditTrail _audit;
    private readonly IUserRepository _userRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IUserSessionRepository _userSessionRepository;

    public UpdateEmployeeCommandHandler(
        IEmployeeProfileRepository employeeRepository,
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IPositionRepository positionRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IUserSessionRepository userSessionRepository)
    {
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _positionRepository = positionRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _currentUser = currentUser;
        _userSessionRepository = userSessionRepository;
    }

    public async Task<Result> Handle(
        UpdateEmployeeCommand request,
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
        var user = await _userRepository.GetByIdWithRolesAndPermissionsAsync(
            employee.UserId,
            cancellationToken);
        if (actor is null ||
            actor.Status != UserStatus.Active ||
            user is null)
        {
            return Result.Failure(CommonErrors.Forbidden);
        }

        var targetIsSuperAdmin = UserAccessRules.IsSuperAdmin(user);
        var actorIsSuperAdmin = UserAccessRules.IsSuperAdmin(actor);
        if (targetIsSuperAdmin && !actorIsSuperAdmin)
            return Result.Failure(CommonErrors.Forbidden);

        var scope = await DepartmentManagerSyncHelper.ResolveEmployeeManagementScopeAsync(
            _currentUser,
            _userRepository,
            _departmentRepository,
            _departmentMemberRepository,
            _employeeRepository,
            cancellationToken);

        if (!scope.CanManageDepartment(employee.DepartmentId))
        {
            return Result.Failure(new Error(
                "Employee.DepartmentForbidden",
                "Bạn chỉ được cập nhật hồ sơ nhân viên thuộc phòng ban mình phụ trách.",
                ErrorType.Forbidden));
        }

        if (!scope.CanManageDepartment(request.DepartmentId))
        {
            return Result.Failure(new Error(
                "Employee.TransferDepartmentForbidden",
                "Bạn không có quyền điều chuyển nhân viên sang phòng ban khác.",
                ErrorType.Forbidden));
        }

        var employeeCode = request.EmployeeCode.Trim().ToUpperInvariant();
        var fullName = request.FullName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(employeeCode))
            return Result.Failure(EmployeeErrors.EmployeeCodeRequired);

        if (string.IsNullOrWhiteSpace(fullName))
            return Result.Failure(EmployeeErrors.FullNameRequired);

        var emailResult = Email.Create(email);
        if (emailResult.IsFailure)
            return Result.Failure(emailResult.Error);

        email = emailResult.Value!.Value;

        var emailChanged = !string.Equals(
            user.Email.Value,
            email,
            StringComparison.OrdinalIgnoreCase);
        if (emailChanged &&
            !await _userRepository.HasVerifiedEmailAsync(
                user.Id,
                email,
                cancellationToken))
        {
            return Result.Failure(new Error(
                "User.EmailNotVerified",
                "Không thể đổi địa chỉ email sang địa chỉ chưa được xác minh.",
                ErrorType.Forbidden));
        }

        var requestedUserStatus = request.IsActive.HasValue
            ? request.IsActive.Value
                ? UserStatus.Active
                : UserStatus.Inactive
            : user.Status;
        var statusChanged = user.Status != requestedUserStatus;
        if (targetIsSuperAdmin &&
            user.Status == UserStatus.Active &&
            requestedUserStatus != UserStatus.Active &&
            await _userRepository.CountActiveSuperAdminsAsync(
                user.Id,
                cancellationToken) == 0)
        {
            return Result.Failure(new Error(
                "User.LastSuperAdmin",
                "Không thể khóa hoặc vô hiệu hóa SUPER_ADMIN cuối cùng.",
                ErrorType.Forbidden));
        }

        if (await _employeeRepository.ExistsByEmployeeCodeAsync(
                employeeCode,
                request.EmployeeId,
                cancellationToken))
        {
            return Result.Failure(EmployeeErrors.EmployeeCodeAlreadyExists);
        }

        if (await _userRepository.ExistsByEmailAsync(email, excludeUserId: employee.UserId, cancellationToken: cancellationToken) ||
            await _employeeRepository.ExistsByEmailAsync(email, excludeId: request.EmployeeId, cancellationToken: cancellationToken))
        {
            return Result.Failure(EmployeeErrors.EmailAlreadyExists);
        }

        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null)
            return Result.Failure(EmployeeErrors.DepartmentNotFound);

        if (!department.IsActive)
            return Result.Failure(EmployeeErrors.DepartmentInactive);

        if (!scope.HasFullAccess && employee.UserId != actorUserId)
        {
            var actorMember = await _departmentMemberRepository.GetMemberAsync(
                employee.DepartmentId,
                actorUserId,
                cancellationToken);
            var targetMember = await _departmentMemberRepository.GetMemberAsync(
                employee.DepartmentId,
                employee.UserId,
                cancellationToken);

            var actorIsDeptHead =
                department.ManagerUserId == actorUserId ||
                (actorMember is { IsActive: true } && actorMember.Role == DepartmentMemberRole.Head);
            var targetIsDeptHead =
                department.ManagerUserId == employee.UserId ||
                (targetMember is { IsActive: true } && targetMember.Role == DepartmentMemberRole.Head);

            if (!actorIsDeptHead && targetIsDeptHead)
            {
                return Result.Failure(new Error(
                    "Employee.CannotModifyDepartmentHead",
                    "Phó phòng không có quyền chỉnh sửa hồ sơ hoặc chức vụ của Trưởng phòng.",
                    ErrorType.Forbidden));
            }
        }

        var position = await _positionRepository.GetByIdAsync(
            request.PositionId,
            cancellationToken);

        if (position is null)
            return Result.Failure(EmployeeErrors.PositionNotFound);

        if (!position.IsActive)
            return Result.Failure(EmployeeErrors.PositionInactive);

        var isManagerPosition = DepartmentManagerSyncHelper.IsManagerPosition(position.Code, position.Name);
        if (!scope.HasFullAccess && isManagerPosition && employee.PositionId != request.PositionId)
        {
            return Result.Failure(new Error(
                "Employee.AssignManagerForbidden",
                "Chỉ Quản trị viên hoặc Nhân sự mới có quyền bổ nhiệm chức danh Trưởng phòng.",
                ErrorType.Forbidden));
        }
        var effectiveActive = request.IsActive ?? employee.IsActive;

        if (isManagerPosition && effectiveActive)
        {
            var (existingMgrId, existingMgrName) =
                await DepartmentManagerSyncHelper.GetExistingDepartmentManagerAsync(
                    department,
                    _departmentMemberRepository,
                    _employeeRepository,
                    cancellationToken);

            if (existingMgrId.HasValue &&
                existingMgrId.Value != Guid.Empty &&
                existingMgrId.Value != employee.UserId)
            {
                var mgrDisplay = string.IsNullOrWhiteSpace(existingMgrName) ? "nhân sự hiện tại" : existingMgrName;
                return Result.Failure(new Error(
                    "Department.ManagerAlreadyExists",
                    $"Phòng ban '{department.Name}' đã có Quản lý ({mgrDisplay}). Mỗi phòng ban chỉ được có 1 Quản lý duy nhất.",
                    ErrorType.Validation));
            }
        }

        var oldValues = new
        {
            employee.EmployeeCode, employee.FullName, employee.Email,
            employee.DepartmentId, employee.PositionId, employee.JoinedDate, employee.IsActive
        };
        var employeeUpdateResult = employee.UpdateDetails(
            employeeCode,
            fullName,
            email);

        if (employeeUpdateResult.IsFailure)
            return employeeUpdateResult;

        var oldDepartmentId = employee.DepartmentId;
        var isDepartmentChanged = oldDepartmentId != request.DepartmentId;

        var departmentResult = employee.ChangeDepartment(request.DepartmentId);
        if (departmentResult.IsFailure)
            return departmentResult;

        if (isDepartmentChanged)
        {
            // Nếu nhân sự rời phòng ban cũ mà đang đứng tên Manager phòng cũ thì gỡ ManagerUserId ở phòng cũ
            var oldDepartment = await _departmentRepository.GetByIdAsync(oldDepartmentId, cancellationToken);
            if (oldDepartment is not null && oldDepartment.ManagerUserId == employee.UserId)
            {
                oldDepartment.SetManager(null);
            }

            // 1. Thu hồi quyền/rời khỏi phòng ban cũ
            var oldMember = await _departmentMemberRepository.GetMemberAsync(
                oldDepartmentId,
                employee.UserId,
                cancellationToken);

            if (oldMember != null && oldMember.IsActive)
            {
                oldMember.Remove();
                _departmentMemberRepository.Update(oldMember);
            }

            // 2. Thêm hoặc khôi phục thành viên trong phòng ban mới
            var targetRole = effectiveActive
                ? DepartmentManagerSyncHelper.MapPositionToDepartmentRole(position.Code, position.Name)
                : DepartmentMemberRole.Member;

            var newMember = await _departmentMemberRepository.GetMemberAsync(
                request.DepartmentId,
                employee.UserId,
                cancellationToken);

            if (newMember != null)
            {
                newMember.Restore(targetRole);
                _departmentMemberRepository.Update(newMember);
            }
            else
            {
                var createdMemberResult = DepartmentMember.Create(
                    request.DepartmentId,
                    employee.UserId,
                    targetRole,
                    DateTime.UtcNow);

                if (createdMemberResult.IsSuccess)
                {
                    await _departmentMemberRepository.AddAsync(createdMemberResult.Value!, cancellationToken);
                }
            }
        }

        // Đồng bộ 2 chiều cùng Transaction giữa Chức vụ bảng Nhân viên <-> Vai trò & Quản lý bảng Phòng ban
        var desiredDeptRole = effectiveActive
            ? DepartmentManagerSyncHelper.MapPositionToDepartmentRole(position.Code, position.Name)
            : DepartmentMemberRole.Member;

        if (desiredDeptRole == DepartmentMemberRole.Head && effectiveActive)
        {
            department.SetManager(employee.UserId);
        }
        else if (department.ManagerUserId == employee.UserId)
        {
            department.SetManager(null);
        }

        if (!isDepartmentChanged)
        {
            var deptMember = await _departmentMemberRepository.GetMemberAsync(
                request.DepartmentId,
                employee.UserId,
                cancellationToken);

            if (deptMember is not null && deptMember.IsActive && deptMember.Role != desiredDeptRole)
            {
                deptMember.ChangeRole(desiredDeptRole);
                _departmentMemberRepository.Update(deptMember);
            }
            else if (deptMember is null && effectiveActive)
            {
                var createdMemberResult = DepartmentMember.Create(
                    request.DepartmentId,
                    employee.UserId,
                    desiredDeptRole,
                    DateTime.UtcNow);
                if (createdMemberResult.IsSuccess)
                {
                    await _departmentMemberRepository.AddAsync(createdMemberResult.Value!, cancellationToken);
                }
            }
        }

        var positionResult = employee.ChangePosition(request.PositionId);
        if (positionResult.IsFailure)
            return positionResult;

        if (request.JoinedDate.HasValue)
        {
            var joinedDateResult = employee.SetJoinedDate(request.JoinedDate.Value);
            if (joinedDateResult.IsFailure)
                return joinedDateResult;
        }

        if (request.IsActive.HasValue)
        {
            var activeResult = employee.SetActive(request.IsActive.Value);
            if (activeResult.IsFailure)
                return activeResult;

            user.Status = request.IsActive.Value
                ? UserStatus.Active
                : UserStatus.Inactive;

            // Đồng bộ trạng thái hoạt động trong phòng ban hiện tại
            var currentMember = await _departmentMemberRepository.GetMemberAsync(
                request.DepartmentId,
                employee.UserId,
                cancellationToken);

            if (currentMember != null)
            {
                if (!request.IsActive.Value && currentMember.IsActive)
                {
                    currentMember.Remove();
                    _departmentMemberRepository.Update(currentMember);
                }
                else if (request.IsActive.Value && !currentMember.IsActive)
                {
                    currentMember.Restore();
                    _departmentMemberRepository.Update(currentMember);
                }
            }
        }

        var userUpdateResult = user.UpdateContactDetails(
            emailResult.Value!,
            fullName);

        if (userUpdateResult.IsFailure)
            return userUpdateResult;

        if (emailChanged)
        {
            user.IsEmailVerified = true;
            user.EmailVerifiedAt = DateTime.UtcNow;
        }

        await _audit.RecordAsync(
        AuditModule.HRM, AuditEntityType.Employee, employee.Id, AuditAction.Update,
        $"Cập nhật nhân viên '{fullName}' (mã: {employeeCode}).",
        oldValues,
        new { EmployeeCode = employeeCode, FullName = fullName, Email = email, request.DepartmentId, request.PositionId, request.JoinedDate, request.IsActive },
        cancellationToken: cancellationToken);

        if (emailChanged || statusChanged)
        {
            await UserAccessRules.RevokeSessionsAsync(
                _userSessionRepository,
                user.Id,
                "Account security attributes changed",
                cancellationToken);
        }

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
