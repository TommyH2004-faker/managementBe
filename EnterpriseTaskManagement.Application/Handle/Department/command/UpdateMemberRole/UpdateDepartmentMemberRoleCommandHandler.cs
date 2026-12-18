using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.UpdateMemberRole;

public sealed class UpdateDepartmentMemberRoleCommandHandler
    : IRequestHandler<UpdateDepartmentMemberRoleCommand, Result>
{
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IDepartmentAccessService _departmentAccessService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IDepartmentRepository? _departmentRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly IPositionRepository? _positionRepository;

    public UpdateDepartmentMemberRoleCommandHandler(
        IDepartmentMemberRepository departmentMemberRepository,
        IDepartmentAccessService departmentAccessService,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IDepartmentRepository? departmentRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        IPositionRepository? positionRepository = null)
    {
        _departmentMemberRepository = departmentMemberRepository;
        _departmentAccessService = departmentAccessService;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _departmentRepository = departmentRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _positionRepository = positionRepository;
    }

    public async Task<Result> Handle(
        UpdateDepartmentMemberRoleCommand request,
        CancellationToken cancellationToken)
    {
        var canManage = await _departmentAccessService.CanManageDepartmentRolesAsync(
            request.DepartmentId,
            cancellationToken);

        if (!canManage)
        {
            return Result.Failure(DepartmentMemberErrors.NotAuthorized);
        }

        var member = await _departmentMemberRepository.GetMemberAsync(
            request.DepartmentId,
            request.UserId,
            cancellationToken);

        if (member is null || !member.IsActive)
        {
            return Result.Failure(DepartmentMemberErrors.MemberNotFound);
        }

        if (request.NewRole == DepartmentMemberRole.Head)
        {
            var exclusiveCheck = await DepartmentManagerSyncHelper.EnsureUserNotManagingAnotherDepartmentAsync(
                request.UserId,
                request.DepartmentId,
                _departmentRepository,
                _departmentMemberRepository,
                _employeeProfileRepository,
                cancellationToken);

            if (exclusiveCheck.IsFailure)
            {
                return Result.Failure(exclusiveCheck.Error);
            }
        }

        var oldRole = member.Role;
        if (member.Role != request.NewRole)
        {
            var changeResult = member.ChangeRole(request.NewRole);
            if (changeResult.IsFailure)
            {
                return Result.Failure(changeResult.Error);
            }

            _departmentMemberRepository.Update(member);
        }

        // 1. Đồng bộ ngay Chức vụ (PositionId) & Phòng ban (DepartmentId) trong bảng EmployeeProfiles cùng Transaction
        await DepartmentManagerSyncHelper.SyncEmployeeProfileForDepartmentRoleAsync(
            request.UserId,
            request.DepartmentId,
            request.NewRole,
            _employeeProfileRepository,
            _positionRepository,
            _departmentMemberRepository,
            cancellationToken);

        var demotedUserIds = new HashSet<Guid>();

        // 2. Nếu nâng lên Trưởng phòng (Head), hạ tất cả Head cũ khác trong phòng về Thành viên (cả DepartmentMember lẫn Position)
        if (request.NewRole == DepartmentMemberRole.Head)
        {
            var currentMembers = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
                request.DepartmentId,
                cancellationToken);

            foreach (var prevHeadSnapshot in currentMembers.Where(m =>
                         m.IsActive &&
                         m.UserId != request.UserId &&
                         m.Role == DepartmentMemberRole.Head))
            {
                demotedUserIds.Add(prevHeadSnapshot.UserId);
                var trackedPrev = await _departmentMemberRepository.GetMemberAsync(
                    request.DepartmentId,
                    prevHeadSnapshot.UserId,
                    cancellationToken) ?? prevHeadSnapshot;

                trackedPrev.ChangeRole(DepartmentMemberRole.Member);
                _departmentMemberRepository.Update(trackedPrev);
            }
        }

        if (_departmentRepository is not null)
        {
            var department = await _departmentRepository.GetByIdAsync(
                request.DepartmentId,
                cancellationToken);

            if (department is not null)
            {
                if (request.NewRole == DepartmentMemberRole.Head)
                {
                    if (department.ManagerUserId.HasValue &&
                        department.ManagerUserId.Value != Guid.Empty &&
                        department.ManagerUserId.Value != request.UserId)
                    {
                        demotedUserIds.Add(department.ManagerUserId.Value);
                    }
                    department.SetManager(request.UserId);
                }
                else if (department.ManagerUserId == request.UserId)
                {
                    var otherMembers = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
                        request.DepartmentId,
                        cancellationToken);
                    var nextHead = otherMembers.FirstOrDefault(m =>
                        m.IsActive && m.UserId != request.UserId && m.Role == DepartmentMemberRole.Head);
                    department.SetManager(nextHead?.UserId);
                }
            }
        }

        foreach (var demotedId in demotedUserIds)
        {
            await DepartmentManagerSyncHelper.SyncEmployeeProfileForDepartmentRoleAsync(
                demotedId,
                request.DepartmentId,
                DepartmentMemberRole.Member,
                _employeeProfileRepository,
                _positionRepository,
                memberRepository: null,
                cancellationToken);
        }

        await _audit.RecordAsync(
            AuditModule.HRM,
            AuditEntityType.DepartmentMember,
            request.DepartmentId,
            AuditAction.Update,
            $"Cập nhật vai trò thành viên '{member.UserId}' trong phòng ban từ {oldRole} sang {request.NewRole}.",
            oldValues: new { Role = oldRole.ToString() },
            newValues: new { Role = request.NewRole.ToString() },
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
