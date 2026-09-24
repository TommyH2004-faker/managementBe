using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ReopenCheckListItem;
public sealed record ReopenChecklistItemCommand(
    Guid Id
) : IRequest<Result>;