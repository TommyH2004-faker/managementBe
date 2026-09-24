
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetTaskChecklists;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Queries.GetCheckList;
public sealed record GetChecklistQuery(
    Guid Id
) : IRequest<Result<ChecklistResponse>>;