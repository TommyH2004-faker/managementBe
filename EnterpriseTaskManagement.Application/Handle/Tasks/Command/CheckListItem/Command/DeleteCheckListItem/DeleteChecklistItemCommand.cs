using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.DeleteCheckListItem;
public sealed record DeleteChecklistItemCommand(
    Guid Id
) : IRequest<Result>;