using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;

[AuthorizePermission(PermissionConstants.Project.ViewDetail)]
public sealed record BoardTasksQuery(Guid ProjectId, Guid BoardId ) : IRequest<Result<IReadOnlyList<TaskCard>>>;
