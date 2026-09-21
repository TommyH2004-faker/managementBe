using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.ProjectTaskQueries;

public sealed record ProjectTasksQuery(
    Guid ProjectId
) : IRequest<Result<IReadOnlyList<TaskCard>>>;