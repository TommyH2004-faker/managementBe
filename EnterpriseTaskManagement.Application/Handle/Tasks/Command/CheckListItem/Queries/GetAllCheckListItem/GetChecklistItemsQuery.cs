using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Queries.GetAllCheckListItem;
public sealed record GetChecklistItemsQuery(
    Guid ChecklistId
) : IRequest<Result<IReadOnlyList<ChecklistItemResponse>>>;