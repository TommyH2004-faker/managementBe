using EnterpriseTaskManagement.Application.DTOs;

using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Queries.GetCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetTaskChecklists;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.TaskManagement.Checklists.Queries.GetChecklist;

public sealed class GetChecklistHandler
    : IRequestHandler<GetChecklistQuery, Result<ChecklistResponse>>
{
    private readonly IChecklistRepository _checklistRepository;

    public GetChecklistHandler(
        IChecklistRepository checklistRepository)
    {
        _checklistRepository = checklistRepository;
    }

    public async Task<Result<ChecklistResponse>> Handle(
        GetChecklistQuery request,
        CancellationToken cancellationToken)
    {
        var checklist = await _checklistRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null)
            return Result.Failure<ChecklistResponse>(
                CommonErrors.NotFound);

        var response = new ChecklistResponse(
            checklist.Id,
            checklist.TaskId,
            checklist.Title,
            checklist.IsCompleted,
            checklist.Items
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.OrderIndex)
                .Select(x => new ChecklistItemResponse(
                    x.Id,
                    x.ChecklistId,
                    x.Content,
                    x.OrderIndex,
                    x.IsCompleted,
                    x.CompletedAt))
                .ToList());

        return Result.Success(response);
    }
}