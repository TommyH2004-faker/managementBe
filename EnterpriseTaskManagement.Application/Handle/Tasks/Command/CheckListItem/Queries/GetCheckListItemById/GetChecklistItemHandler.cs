using EnterpriseTaskManagement.Application.DTOs;


using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Queries.GetCheckListItemById;
public sealed class GetChecklistItemHandler
    : IRequestHandler<
        GetChecklistItemQuery,
        Result<ChecklistItemResponse>>
{
    private readonly IChecklistItemRepository _repository;

    public GetChecklistItemHandler(
        IChecklistItemRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<ChecklistItemResponse>> Handle(
        GetChecklistItemQuery request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null)
            return Result.Failure<ChecklistItemResponse>(
                CommonErrors.NotFound);

        var response = new ChecklistItemResponse(
            item.Id,
            item.ChecklistId,
            item.Content,
            item.OrderIndex,
            item.IsCompleted,
            item.CompletedAt);

        return Result.Success(response);
    }
}