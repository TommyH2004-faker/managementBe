using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Update;

public class UpdateDepartmentCommandHandler
    : IRequestHandler<UpdateDepartmentCommand, Result<DepartmentResponse>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentAccessService _departmentAccessService;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly IUserRepository? _userRepository;
    private readonly IPositionRepository? _positionRepository;

    public UpdateDepartmentCommandHandler(
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IDepartmentRepository departmentRepository,
        IDepartmentAccessService departmentAccessService,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        IUserRepository? userRepository = null,
        IPositionRepository? positionRepository = null)
    {
        _unitOfWork = unitOfWork;
        _audit = audit;
        _departmentRepository = departmentRepository;
        _departmentAccessService = departmentAccessService;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _userRepository = userRepository;
        _positionRepository = positionRepository;
    }

    public async Task<Result<DepartmentResponse>> Handle(
        UpdateDepartmentCommand request,
        CancellationToken cancellationToken)
    {
        var canManage = await _departmentAccessService.CanManageDepartmentAsync(
            request.Id,
            cancellationToken);

        if (!canManage)
        {
            return Result.Failure<DepartmentResponse>(DepartmentMemberErrors.NotAuthorized);
        }

        var department = await _departmentRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (department == null)
        {
            return Result.Failure<DepartmentResponse>(CommonErrors.NotFound);
        }

        if (!string.IsNullOrWhiteSpace(request.Code) && department.Code != request.Code)
        {
            var codeExists = await _departmentRepository.ExistsByCodeAsync(
                request.Code,
                request.Id,
                cancellationToken);

            if (codeExists)
            {
                return Result.Failure<DepartmentResponse>(
                    new Error("CodeAlreadyExists", "Mã phòng ban đã tồn tại"));
            }
        }

        if (!string.IsNullOrWhiteSpace(request.Name) && department.Name != request.Name)
        {
            var nameExists = await _departmentRepository.ExistsByNameAsync(
                request.Name,
                request.Id,
                cancellationToken);

            if (nameExists)
            {
                return Result.Failure<DepartmentResponse>(
                    new Error("NameAlreadyExists", "Tên phòng ban đã tồn tại"));
            }
        }

        var oldValues = new
        {
            department.Code,
            department.Name,
            department.Description,
            department.IsActive,
            department.ManagerUserId
        };

        var updateResult = department.Update(
            request.Code,
            request.IsActive,
            request.Name,
            request.Description ?? string.Empty);

        if (updateResult.IsFailure)
            return Result.Failure<DepartmentResponse>(updateResult.Error);

        var targetManagerId = request.ManagerUserId ?? request.ManagerId;
        if ((targetManagerId.HasValue && targetManagerId.Value != Guid.Empty) || request.ClearManager)
        {
            var syncResult = await DepartmentManagerSyncHelper.SyncManagerAndHeadAsync(
                department,
                request.ClearManager ? null : targetManagerId,
                clearWhenNull: request.ClearManager,
                _departmentMemberRepository,
                _employeeProfileRepository,
                _userRepository,
                cancellationToken,
                _departmentRepository,
                _positionRepository);

            if (syncResult.IsFailure)
                return Result.Failure<DepartmentResponse>(syncResult.Error);
        }

        await _audit.RecordAsync(
            AuditModule.HRM,
            AuditEntityType.Department,
            department.Id,
            AuditAction.Update,
            $"Cập nhật phòng ban '{department.Name}' (mã: {department.Code}).",
            oldValues,
            new
            {
                department.Code,
                department.Name,
                department.Description,
                department.IsActive,
                department.ManagerUserId
            },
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
            managerEmail));
    }
}
