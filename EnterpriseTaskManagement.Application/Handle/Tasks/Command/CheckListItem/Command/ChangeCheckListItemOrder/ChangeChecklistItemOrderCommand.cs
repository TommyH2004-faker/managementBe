using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ChangeCheckListItemOrder;
public sealed record ChangeChecklistItemOrderCommand(
    Guid Id,
    int OrderIndex
) : IRequest<Result>;