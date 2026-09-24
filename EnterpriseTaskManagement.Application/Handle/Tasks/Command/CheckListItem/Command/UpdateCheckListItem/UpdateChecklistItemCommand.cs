using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.UpdateCheckListItem;
public sealed record UpdateChecklistItemCommand(
    Guid Id,
    string Content
) : IRequest<Result>;