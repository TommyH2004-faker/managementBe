using EnterpriseTaskManagement.Application.Handle.Tasks.Query.GetTaskDetail;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;

public sealed record GetTaskDetailQuery(
    Guid TaskId
) : IRequest<Result<TaskDetailResponse>>;