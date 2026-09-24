using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CompleteCheckListItem;
public sealed record CompleteChecklistItemCommand(
    Guid Id
) : IRequest<Result>;