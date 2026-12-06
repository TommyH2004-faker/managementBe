using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.AddMember;

public sealed class AddDepartmentMemberCommandHandler
    : IRequestHandler<AddDepartmentMemberCommand, Result<DepartmentMemberResponse>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IDepartmentMemberRepository _departmentMemberRepository;
    private readonly IDepartmentAccessService _departmentAccessService;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IPositionRepository? _positionRepository;

    public AddDepartmentMemberCommandHandler(
        IDepartmentRepository departmentRepository,
        IDepartmentMemberRepository departmentMemberRepository,
        IDepartmentAccessService departmentAccessService,
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail audit,
        IPositionRepository? positionRepository = null)
    {
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _departmentAccessService = departmentAccessService;
        _userRepository = userRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _positionRepository = positionRepository;
    }

    public async Task<Result<DepartmentMemberResponse>> Handle(
        AddDepartmentMemberCommand request,
        CancellationToken cancellationToken)
    {
        // 0. Kiểm tra quyền quản lý phòng ban cụ thể (Admin hoặc Trưởng/Phó phòng của chính phòng này)
        var canManage = await _departmentAccessService.CanManageDepartmentAsync(
            request.DepartmentId,
            cancellationToken);

        if (!canManage)
        {
            return Result.Failure<DepartmentMemberResponse>(DepartmentMemberErrors.NotAuthorized);
        }

        // 1. Kiểm tra phòng ban tồn tại và active
        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null)
        {
            return Result.Failure<DepartmentMemberResponse>(DepartmentError.NotFound);
        }

        if (!department.IsActive)
        {
            return Result.Failure<DepartmentMemberResponse>(DepartmentMemberErrors.DepartmentInactive);
        }

        // 2. Kiểm tra user tồn tại
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure<DepartmentMemberResponse>(DepartmentMemberErrors.UserNotFound);
        }

        // 3. Kiểm tra hồ sơ nhân viên
        var employee = await _employeeProfileRepository.GetByUserIdAsync(
            request.UserId,
            cancellationToken);

        if (employee is null)
        {
            return Result.Failure<DepartmentMemberResponse>(DepartmentMemberErrors.EmployeeProfileNotFound);
        }

        // Ràng buộc 1-1: Nếu thêm với vai trò Trưởng phòng (Head), kiểm tra không đang làm Quản lý ở phòng ban khác
        if (request.Role == DepartmentMemberRole.Head)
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
                return Result.Failure<DepartmentMemberResponse>(exclusiveCheck.Error);
            }
        }

        // 4. Kiểm tra thành viên hiện có trong phòng ban
        var existingMember = await _departmentMemberRepository.GetMemberAsync(
            request.DepartmentId,
            request.UserId,
            cancellationToken);

        DepartmentMember member;

        if (existingMember is not null)
        {
            if (existingMember.IsActive)
            {
                return Result.Failure<DepartmentMemberResponse>(DepartmentMemberErrors.MemberAlreadyExists);
            }

            // Đã từng là thành viên nhưng bị xóa -> khôi phục
            var restoreResult = existingMember.Restore(request.Role);
            if (restoreResult.IsFailure)
            {
                return Result.Failure<DepartmentMemberResponse>(restoreResult.Error);
            }

            member = existingMember;
            _departmentMemberRepository.Update(member);

            await _audit.RecordAsync(
                AuditModule.HRM,
                AuditEntityType.DepartmentMember,
                request.DepartmentId,
                AuditAction.AddMember,
                $"Khôi phục nhân viên '{employee.FullName}' vào phòng ban '{department.Name}' với vai trò {request.Role}.",
                newValues: new
                {
                    request.DepartmentId,
                    request.UserId,
                    Role = request.Role.ToString()
                },
                cancellationToken: cancellationToken);
        }
        else
        {
            var createResult = DepartmentMember.Create(
                request.DepartmentId,
                request.UserId,
                request.Role);

            if (createResult.IsFailure)
            {
                return Result.Failure<DepartmentMemberResponse>(createResult.Error);
            }

            member = createResult.Value!;
            await _departmentMemberRepository.AddAsync(member, cancellationToken);

            await _audit.RecordAsync(
                AuditModule.HRM,
                AuditEntityType.DepartmentMember,
                request.DepartmentId,
                AuditAction.AddMember,
                $"Thêm nhân viên '{employee.FullName}' vào phòng ban '{department.Name}' với vai trò {request.Role}.",
                newValues: new
                {
                    request.DepartmentId,
                    request.UserId,
                    Role = request.Role.ToString()
                },
                cancellationToken: cancellationToken);
        }

        // Đồng bộ ngay Chức vụ (PositionId) & Phòng ban (DepartmentId) trong bảng EmployeeProfiles cùng Transaction
        await DepartmentManagerSyncHelper.SyncEmployeeProfileForDepartmentRoleAsync(
            request.UserId,
            request.DepartmentId,
            request.Role,
            _employeeProfileRepository,
            _positionRepository,
            _departmentMemberRepository,
            cancellationToken);

        if (request.Role == DepartmentMemberRole.Head)
        {
            var prevManagerUserId = department.ManagerUserId;
            department.SetManager(request.UserId);
            var activeMembers = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
                request.DepartmentId,
                cancellationToken);

            var demotedUserIds = new HashSet<Guid>();
            if (prevManagerUserId.HasValue &&
                prevManagerUserId.Value != Guid.Empty &&
                prevManagerUserId.Value != request.UserId)
            {
                demotedUserIds.Add(prevManagerUserId.Value);
            }

            foreach (var prevHeadSnapshot in activeMembers.Where(m =>
                         m.IsActive &&
                         m.Role == DepartmentMemberRole.Head &&
                         m.UserId != request.UserId))
            {
                demotedUserIds.Add(prevHeadSnapshot.UserId);
                var trackedPrevHead = await _departmentMemberRepository.GetMemberAsync(
                    request.DepartmentId,
                    prevHeadSnapshot.UserId,
                    cancellationToken) ?? prevHeadSnapshot;
                trackedPrevHead.ChangeRole(DepartmentMemberRole.Member);
                _departmentMemberRepository.Update(trackedPrevHead);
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
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new DepartmentMemberResponse
        {
            Id = member.Id,
            DepartmentId = member.DepartmentId,
            UserId = member.UserId,
            EmployeeCode = employee.EmployeeCode,
            FullName = employee.FullName,
            Email = employee.Email,
            AvatarUrl = user.AvatarUrl,
            Role = member.Role,
            RoleName = GetRoleDisplayName(member.Role),
            PositionName = employee.Position?.Name,
            JoinedDate = member.JoinedDate,
            LeftDate = member.LeftDate,
            IsActive = member.IsActive
        };

        return Result.Success(response);
    }

    private static string GetRoleDisplayName(DepartmentMemberRole role) => role switch
    {
        DepartmentMemberRole.Head => "Trưởng phòng",
        DepartmentMemberRole.DeputyHead => "Phó phòng",
        DepartmentMemberRole.Member => "Thành viên",
        _ => role.ToString()
    };
}

