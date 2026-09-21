using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;

public sealed record BoardTasksQuery(Guid ProjectId, Guid BoardId ) : IRequest<Result<IReadOnlyList<TaskCard>>>;
