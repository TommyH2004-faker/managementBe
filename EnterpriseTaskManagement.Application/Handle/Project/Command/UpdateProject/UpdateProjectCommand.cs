using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;

[AuthorizePermission(PermissionConstants.Project.Update)]
public sealed record UpdateProjectCommand(
    Guid ProjectId,
    string Name,
    string Description,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectPriority Priority,
    Guid? ManagerId = null) : IRequest<Result>;
