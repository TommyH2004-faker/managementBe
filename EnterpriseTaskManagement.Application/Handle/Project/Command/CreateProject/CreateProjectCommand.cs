using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;

[AuthorizePermission(PermissionConstants.Project.Create)]
public sealed record CreateProjectCommand(
    string Code,
    string Name,
    string Description,
    Guid DepartmentId,
    Guid ManagerId,
    IReadOnlyCollection<Guid> MemberIds,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectPriority Priority) : IRequest<Result<ProjectDetail>>;
