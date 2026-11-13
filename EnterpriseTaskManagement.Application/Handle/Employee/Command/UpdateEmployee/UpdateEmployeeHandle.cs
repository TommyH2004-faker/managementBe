using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Organization;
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

    public UpdateEmployeeCommandHandler(
        IEmployeeProfileRepository employeeRepository,
        IUserRepository userRepository,
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IPositionRepository positionRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _positionRepository = positionRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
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

        if (await _employeeRepository.ExistsByEmployeeCodeAsync(
                employeeCode,
                request.EmployeeId,
                cancellationToken))
        {
            return Result.Failure(EmployeeErrors.EmployeeCodeAlreadyExists);
        }

        var existingUser = await _userRepository.GetByEmailAsync(
            email,
            cancellationToken);

        if (existingUser is not null && existingUser.Id != employee.UserId)
            return Result.Failure(EmployeeErrors.EmailAlreadyExists);

        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null)
            return Result.Failure(EmployeeErrors.DepartmentNotFound);

        if (!department.IsActive)
            return Result.Failure(EmployeeErrors.DepartmentInactive);

        var position = await _positionRepository.GetByIdAsync(
            request.PositionId,
            cancellationToken);

        if (position is null)
            return Result.Failure(EmployeeErrors.PositionNotFound);

        if (!position.IsActive)
            return Result.Failure(EmployeeErrors.PositionInactive);

        var user = await _userRepository.GetByIdAsync(
            employee.UserId,
            cancellationToken);

        if (user is null)
            return Result.Failure(CommonErrors.NotFound);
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
            var newMember = await _departmentMemberRepository.GetMemberAsync(
                request.DepartmentId,
                employee.UserId,
                cancellationToken);

            if (newMember != null)
            {
                newMember.Restore(DepartmentMemberRole.Member);
                _departmentMemberRepository.Update(newMember);
            }
            else
            {
                var createdMemberResult = DepartmentMember.Create(
                    request.DepartmentId,
                    employee.UserId,
                    DepartmentMemberRole.Member,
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
        await _audit.RecordAsync(
        AuditModule.HRM, AuditEntityType.Employee, employee.Id, AuditAction.Update,
        $"Cập nhật nhân viên '{fullName}' (mã: {employeeCode}).",
        oldValues,
        new { EmployeeCode = employeeCode, FullName = fullName, Email = email, request.DepartmentId, request.PositionId, request.JoinedDate, request.IsActive },
        cancellationToken: cancellationToken);
        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
