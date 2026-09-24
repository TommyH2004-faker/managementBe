using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Queries.GetTaskLabels;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Queries.GetTaskLabelsQuery;
public sealed record GetTaskLabelsQuery(
    Guid TaskId
) : IRequest<Result<IReadOnlyList<TaskLabelResponse>>>;