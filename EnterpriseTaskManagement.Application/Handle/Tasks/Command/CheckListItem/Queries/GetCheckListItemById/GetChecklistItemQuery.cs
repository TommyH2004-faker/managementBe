using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Queries.GetCheckListItemById;
public sealed record GetChecklistItemQuery(
    Guid Id
) : IRequest<Result<ChecklistItemResponse>>;