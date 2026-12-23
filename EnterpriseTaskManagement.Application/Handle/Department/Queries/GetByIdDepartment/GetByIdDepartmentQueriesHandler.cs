using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using DepartmentMemberEntity = EnterpriseTaskManagement.Domain.Entities.Organization.DepartmentMember;

namespace EnterpriseTaskManagement.Application.Handle.Department.Queries.GetByIdDepartment;

public class GetByIdDepartmentQueriesHandler
    : IRequestHandler<GetByIdDepartmentQueries, Result<DepartmentResponse>>
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IDepartmentAccessService? _departmentAccessService;

    public GetByIdDepartmentQueriesHandler(
        IDepartmentRepository departmentRepository,
        IUnitOfWork unitOfWork,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        ICurrentUser? currentUser = null,
        IDepartmentAccessService? departmentAccessService = null)
    {
        _departmentRepository = departmentRepository;
        _unitOfWork = unitOfWork;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _currentUser = currentUser;
        _departmentAccessService = departmentAccessService;
    }

    public async Task<Result<DepartmentResponse>> Handle(
        GetByIdDepartmentQueries request,
        CancellationToken cancellationToken)
    {
        if (_currentUser is null ||
            (!_currentUser.IsAdmin &&
             (_departmentAccessService is null ||
              !await _departmentAccessService.CanViewDepartmentAsync(
                  request.departmentId,
                  cancellationToken))))
        {
            return Result.Failure<DepartmentResponse>(
                new Error(
                    "Department.Forbidden",
                    "Bạn chỉ được xem chi tiết phòng ban nơi mình đang là thành viên.",
                    ErrorType.Forbidden));
        }

        var department = await _departmentRepository.GetByIdAsync(
            request.departmentId,
            cancellationToken);

        if (department is null)
        {
            return Result.Failure<DepartmentResponse>(
                new Error("NotFound", "Không tìm thấy phòng ban"));
        }

        IReadOnlyList<EmployeeResponseDto> allEmployees = Array.Empty<EmployeeResponseDto>();
        Dictionary<Guid, EmployeeResponseDto> employeesByUserId = new();
        if (_employeeProfileRepository is not null)
        {
            allEmployees = await _employeeProfileRepository.GetAllAsync(
                includeInactive: true,
                cancellationToken: cancellationToken) ?? Array.Empty<EmployeeResponseDto>();

            foreach (var emp in allEmployees)
            {
                if (emp.UserId != Guid.Empty && !employeesByUserId.ContainsKey(emp.UserId))
                {
                    employeesByUserId[emp.UserId] = emp;
                }
            }
        }

        List<DepartmentMemberEntity>? activeMembers = null;
        var distinctMemberIds = new HashSet<Guid>();
        foreach (var emp in allEmployees.Where(e => e.IsActive && e.DepartmentId == department.Id && e.UserId != Guid.Empty))
        {
            distinctMemberIds.Add(emp.UserId);
        }

        if (_departmentMemberRepository is not null)
        {
            var members = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
                department.Id,
                cancellationToken) ?? new List<DepartmentMemberEntity>();
            activeMembers = members.Where(m => m.IsActive).ToList();
            foreach (var m in activeMembers.Where(m => m.UserId != Guid.Empty))
            {
                distinctMemberIds.Add(m.UserId);
            }
        }

        var (effectiveManagerId, managerName, managerEmail) =
            DepartmentManagerSyncHelper.ResolveEffectiveManagerFromLoaded(
                department,
                activeMembers,
                allEmployees,
                employeesByUserId);

        if (effectiveManagerId.HasValue && effectiveManagerId.Value != Guid.Empty)
        {
            distinctMemberIds.Add(effectiveManagerId.Value);
        }

        var actorCandidateIds = new HashSet<Guid>();
        if (_currentUser?.UserId is Guid currentUid && currentUid != Guid.Empty)
        {
            actorCandidateIds.Add(currentUid);
            if (_currentUser.EmployeeId is Guid currentEmpId && currentEmpId != Guid.Empty)
                actorCandidateIds.Add(currentEmpId);
            if (employeesByUserId.TryGetValue(currentUid, out var currentEmp) && currentEmp.Id != Guid.Empty)
                actorCandidateIds.Add(currentEmp.Id);
        }

        var actorMember = actorCandidateIds.Count > 0 && activeMembers is not null
            ? activeMembers.FirstOrDefault(m => actorCandidateIds.Contains(m.UserId))
            : null;
        var isHead = actorCandidateIds.Count > 0 &&
            ((department.ManagerUserId.HasValue && actorCandidateIds.Contains(department.ManagerUserId.Value)) ||
             actorMember?.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head);
        var isDeputy = !isHead && actorMember?.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.DeputyHead;
        var currentUserRole = isHead
            ? Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head.ToString()
            : isDeputy
                ? Domain.Enums.OrganizationEnum.DepartmentMemberRole.DeputyHead.ToString()
                : actorMember is not null
                    ? Domain.Enums.OrganizationEnum.DepartmentMemberRole.Member.ToString()
                    : null;
        var canCreateProject = (_currentUser?.IsAdmin ?? false) || isHead || isDeputy;

        return Result.Success(new DepartmentResponse(
            department.Id,
            department.Code,
            department.Name,
            department.IsActive,
            department.Description,
            effectiveManagerId,
            department.CreatedAt,
            department.UpdatedAt,
            managerName,
            managerEmail,
            distinctMemberIds.Count,
            currentUserRole,
            canCreateProject));
    }
}
