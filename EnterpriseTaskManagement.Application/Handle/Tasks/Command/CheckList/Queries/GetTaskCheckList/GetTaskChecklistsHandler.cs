using EnterpriseTaskManagement.Application.DTOs;

using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Queries.GetCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetTaskChecklists;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.TaskManagement.Checklists.Queries.GetTaskChecklists;

public sealed class GetTaskChecklistsHandler
    : IRequestHandler<
        GetTaskChecklistsQuery,
        Result<IReadOnlyList<ChecklistResponse>>>
{
    private readonly IChecklistRepository _checklistRepository;

    public GetTaskChecklistsHandler(
        IChecklistRepository checklistRepository)
    {
        _checklistRepository = checklistRepository;
    }

    public async Task<Result<IReadOnlyList<ChecklistResponse>>> Handle(
        GetTaskChecklistsQuery request,
        CancellationToken cancellationToken)
    {
        var checklists =
            await _checklistRepository.GetByTaskIdAsync(
                request.TaskId,
                cancellationToken);

        var response = checklists
            .Select(checklist =>
                new ChecklistResponse(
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
                        .ToList()))
            .ToList();

        return Result.Success<IReadOnlyList<ChecklistResponse>>(
            response);
    }
}