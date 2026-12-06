using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Create;

public sealed class CreateDepartmentCommandHandler
    : IRequestHandler<CreateDepartmentCommand, Result<DepartmentResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IAuditTrail _auditTrail;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentRequestContext _requestContext;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly IUserRepository? _userRepository;
    private readonly IPositionRepository? _positionRepository;

    public CreateDepartmentCommandHandler(
        IUnitOfWork unitOfWork,
        IDepartmentRepository departmentRepository,
        IAuditTrail auditTrail,
        ICurrentUser currentUser,
        ICurrentRequestContext requestContext,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        IUserRepository? userRepository = null,
        IPositionRepository? positionRepository = null)
    {
        _unitOfWork = unitOfWork;
        _departmentRepository = departmentRepository;
        _auditTrail = auditTrail;
        _currentUser = currentUser;
        _requestContext = requestContext;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _userRepository = userRepository;
        _positionRepository = positionRepository;
    }

    public async Task<Result<DepartmentResponse>> Handle(
        CreateDepartmentCommand request,
        CancellationToken cancellationToken)
    {
        var codeExists = await _departmentRepository.ExistsByCodeAsync(
            request.Code, null, cancellationToken);

        if (codeExists)
        {
            return Result.Failure<DepartmentResponse>(
                new Error("CodeAlreadyExists", "Mã phòng ban đã tồn tại"));
        }

        var nameExists = await _departmentRepository.ExistsByNameAsync(
            request.Name, null, cancellationToken);

        if (nameExists)
        {
            return Result.Failure<DepartmentResponse>(
                new Error("NameAlreadyExists", "Tên phòng ban đã tồn tại"));
        }

        var result = Domain.Entities.Organization.Department.Create(
            request.Code,
            request.Name,
            request.Description,
            request.IsActive);

        if (result.IsFailure)
            return Result.Failure<DepartmentResponse>(result.Error);

        var department = result.Value!;

        if (request.ManagerUserId.HasValue && request.ManagerUserId.Value != Guid.Empty)
        {
            var syncResult = await DepartmentManagerSyncHelper.SyncManagerAndHeadAsync(
                department,
                request.ManagerUserId,
                clearWhenNull: false,
                _departmentMemberRepository,
                _employeeProfileRepository,
                _userRepository,
                cancellationToken,
                _departmentRepository,
                _positionRepository);

            if (syncResult.IsFailure)
                return Result.Failure<DepartmentResponse>(syncResult.Error);
        }

        await _departmentRepository.AddAsync(department, cancellationToken);

        var newValues = JsonSerializer.Serialize(new
        {
            department.Id,
            department.Code,
            department.Name,
            department.Description,
            department.IsActive,
            department.ManagerUserId
        });

        await _auditTrail.RecordAsync(
            AuditModule.HRM,
            AuditEntityType.Department,
            department.Id,
            AuditAction.Create,
            $"Tạo phòng ban '{department.Name}'",
            newValues: newValues,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        string? managerName = null;
        string? managerEmail = null;
        if (department.ManagerUserId.HasValue && _employeeProfileRepository is not null)
        {
            var profile = await _employeeProfileRepository.GetByUserIdAsync(
                department.ManagerUserId.Value,
                cancellationToken);
            managerName = profile?.FullName;
            managerEmail = profile?.Email;
        }

        return Result.Success(new DepartmentResponse(
            department.Id,
            department.Code,
            department.Name,
            department.IsActive,
            department.Description,
            department.ManagerUserId,
            department.CreatedAt,
            department.UpdatedAt,
            managerName,
            managerEmail,
            department.ManagerUserId.HasValue ? 1 : 0));
    }
}
