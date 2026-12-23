using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.UpdateMemberPosition;

public sealed class UpdateDepartmentMemberPositionCommandHandler
    : IRequestHandler<UpdateDepartmentMemberPositionCommand, Result>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IEmployeeProfileRepository _employeeRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateDepartmentMemberPositionCommandHandler(
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IEmployeeProfileRepository employeeRepository,
        IPositionRepository positionRepository,
        IUserRepository userRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeRepository = employeeRepository;
        _positionRepository = positionRepository;
        _userRepository = userRepository;
        _currentUser = currentUser;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateDepartmentMemberPositionCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Forbidden);

        var actor = await _userRepository.GetByIdWithRolesAndPermissionsAsync(actorUserId, cancellationToken);
        var targetUser = await _userRepository.GetByIdWithRolesAndPermissionsAsync(request.UserId, cancellationToken);
        if (actor is null || actor.Status != UserStatus.Active || targetUser is null)
            return Result.Failure(CommonErrors.Forbidden);

        if (UserAccessRules.IsSuperAdmin(targetUser) && !UserAccessRules.IsSuperAdmin(actor))
            return Result.Failure(CommonErrors.Forbidden);

        var department = await _departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken);
        if (department is null)
            return Result.Failure(DepartmentError.NotFound);

        if (!department.IsActive)
            return Result.Failure(EmployeeErrors.DepartmentInactive);

        var scope = await DepartmentManagerSyncHelper.ResolveEmployeeManagementScopeAsync(
            _currentUser,
            _userRepository,
            _departmentRepository,
            _departmentMemberRepository,
            _employeeRepository,
            cancellationToken);

        if (!scope.CanManageDepartment(request.DepartmentId))
        {
            return Result.Failure(new Error(
                "Employee.DepartmentForbidden",
                "Bạn chỉ được cập nhật chức vụ cho thành viên thuộc phòng ban mình phụ trách.",
                ErrorType.Forbidden));
        }

        var empSnapshot = await _employeeRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        if (empSnapshot is null)
            return Result.Failure(EmployeeErrors.NotFound);

        var employee = await _employeeRepository.GetByIdForUpdateAsync(empSnapshot.Id, cancellationToken);
        if (employee is null || employee.IsDeleted)
            return Result.Failure(EmployeeErrors.NotFound);

        if (employee.DepartmentId != request.DepartmentId)
        {
            return Result.Failure(new Error(
                "DepartmentMember.DepartmentMismatch",
                "Hồ sơ nhân sự của thành viên này hiện không thuộc phòng ban đang chọn.",
                ErrorType.Validation));
        }

        if (!scope.HasFullAccess && request.UserId != actorUserId)
        {
            var actorMember = await _departmentMemberRepository.GetMemberAsync(
                request.DepartmentId,
                actorUserId,
                cancellationToken);
            var targetMember = await _departmentMemberRepository.GetMemberAsync(
                request.DepartmentId,
                request.UserId,
                cancellationToken);

            var actorIsHead =
                department.ManagerUserId == actorUserId ||
                (actorMember is { IsActive: true } && actorMember.Role == DepartmentMemberRole.Head);
            var targetIsHead =
                department.ManagerUserId == request.UserId ||
                (targetMember is { IsActive: true } && targetMember.Role == DepartmentMemberRole.Head);

            if (!actorIsHead && targetIsHead)
            {
                return Result.Failure(new Error(
                    "Employee.CannotModifyDepartmentHead",
                    "Phó phòng không có quyền chỉnh sửa chức vụ của Trưởng phòng.",
                    ErrorType.Forbidden));
            }
        }

        var position = await _positionRepository.GetByIdAsync(request.PositionId, cancellationToken);
        if (position is null)
            return Result.Failure(EmployeeErrors.PositionNotFound);

        if (!position.IsActive)
            return Result.Failure(EmployeeErrors.PositionInactive);

        if (position.DepartmentId.HasValue &&
            position.DepartmentId.Value != Guid.Empty &&
            position.DepartmentId.Value != request.DepartmentId)
        {
            return Result.Failure(new Error(
                "Position.DepartmentMismatch",
                "Chức vụ đã chọn thuộc phòng ban khác. Chỉ được gán chức vụ riêng của phòng này hoặc chức vụ dùng chung toàn công ty.",
                ErrorType.Validation));
        }

        var oldPositionId = employee.PositionId;
        if (oldPositionId == position.Id)
            return Result.Success();

        var changeResult = employee.ChangePosition(position.Id);
        if (changeResult.IsFailure)
            return Result.Failure(changeResult.Error);

        await _audit.RecordAsync(
            AuditModule.HRM,
            AuditEntityType.Employee,
            employee.Id,
            AuditAction.Update,
            $"Cập nhật chức vụ của nhân viên '{employee.FullName}' trong phòng ban '{department.Name}' thành '{position.Name}'.",
            oldValues: new { PositionId = oldPositionId },
            newValues: new { PositionId = position.Id, PositionCode = position.Code, PositionName = position.Name },
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
