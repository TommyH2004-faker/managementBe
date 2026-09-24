

using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Queries.GetAllCheckListItem;
public sealed class GetChecklistItemsHandler
    : IRequestHandler<
        GetChecklistItemsQuery,
        Result<IReadOnlyList<ChecklistItemResponse>>>
{
    private readonly IChecklistItemRepository _repository;

    public GetChecklistItemsHandler(
        IChecklistItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<ChecklistItemResponse>>> Handle(
        GetChecklistItemsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await _repository.GetByChecklistIdAsync(
            request.ChecklistId,
            cancellationToken);

        var response = items
            .Select(item => new ChecklistItemResponse(
                item.Id,
                item.ChecklistId,
                item.Content,
                item.OrderIndex,
                item.IsCompleted,
                item.CompletedAt))
            .ToList();

        return Result.Success<IReadOnlyList<ChecklistItemResponse>>(
            response);
    }
}