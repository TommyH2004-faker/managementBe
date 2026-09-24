using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CreateCheckListItem;
public sealed record CreateChecklistItemCommand(
    Guid ChecklistId,
    string Content,
    int OrderIndex
) : IRequest<Result<Guid>>;