using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.ProjectTaskQueries;

[AuthorizePermission(PermissionConstants.Project.ViewDetail)]
public sealed record ProjectTasksQuery(
    Guid ProjectId
) : IRequest<Result<IReadOnlyList<TaskCard>>>;