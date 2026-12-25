using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberByProjectId;

public sealed class GetMemberByProjectIdQueryHandler
    : IRequestHandler<
        GetMemberByProjectIdQuery,
        Result<List<MemberDto>>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IDepartmentRepository? _departmentRepository;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;

    public GetMemberByProjectIdQueryHandler(
        IProjectRepository projectRepository,
        IDepartmentRepository? departmentRepository = null,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null)
    {
        _projectRepository = projectRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
    }

    public async Task<Result<List<MemberDto>>> Handle(
        GetMemberByProjectIdQuery request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        Guid? deptManagerUserId = null;
        if (project is not null && project.DepartmentId != Guid.Empty && _departmentRepository is not null)
        {
            var dept = await _departmentRepository.GetByIdAsync(project.DepartmentId, cancellationToken);
            if (dept is not null)
            {
                var (resolvedDeptMgrId, _) = await DepartmentManagerSyncHelper.GetExistingDepartmentManagerAsync(
                    dept,
                    _departmentMemberRepository,
                    _employeeProfileRepository,
                    cancellationToken);
                deptManagerUserId = resolvedDeptMgrId ?? dept.ManagerUserId;
            }
        }

        var members =
            await _projectRepository.GetMembersByProjectIdAsync(
                request.ProjectId,
                cancellationToken);

        var result = members
            .Where(m =>
                m.IsActive &&
                m.User != null &&
                !m.User.IsDeleted &&
                m.User.Status == Domain.Enums.IdentityEnum.UserStatus.Active &&
                m.User.EmployeeProfile != null &&
                !m.User.EmployeeProfile.IsDeleted &&
                m.User.EmployeeProfile.IsActive)
            .Select(m =>
            {
                var empId = m.User.EmployeeProfile!.Id;
                var uid = m.EmployeeId;
                var isPm = m.Role == ProjectMemberRole.ProjectManager ||
                           (project is not null && (project.ManagerId == uid || project.ManagerId == empId));
                var isDeptMgr = deptManagerUserId.HasValue &&
                                (deptManagerUserId.Value == uid || deptManagerUserId.Value == empId);

                return new MemberDto
                {
                    Id = m.EmployeeId,
                    UserId = m.User.Id,
                    EmployeeId = empId,
                    Name = m.User.EmployeeProfile.FullName,
                    Email = m.User.EmployeeProfile.Email,
                    Role = m.User.UserRoles
                        .Where(ur => ur.Role != null)
                        .Select(ur => ur.Role.Code.ToString())
                        .FirstOrDefault() ?? string.Empty,
                    ProjectRole = m.Role.ToString(),
                    Department =
                        m.User.EmployeeProfile.Department != null
                            ? m.User.EmployeeProfile.Department.Name
                            : string.Empty,
                    IsProjectManager = isPm,
                    IsDepartmentManager = isDeptMgr
                };
            })
            .ToList();

        return Result.Success(result);
    }
}