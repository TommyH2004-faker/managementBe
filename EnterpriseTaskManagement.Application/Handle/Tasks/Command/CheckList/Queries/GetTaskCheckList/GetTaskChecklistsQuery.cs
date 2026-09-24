
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetTaskChecklists;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Queries.GetCheckList;
public sealed record GetTaskChecklistsQuery(
    Guid TaskId
) : IRequest<Result<IReadOnlyList<ChecklistResponse>>>;