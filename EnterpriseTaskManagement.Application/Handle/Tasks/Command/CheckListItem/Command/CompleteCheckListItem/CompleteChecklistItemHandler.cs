using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CompleteCheckListItem;

public sealed class CompleteChecklistItemHandler
    : IRequestHandler<CompleteChecklistItemCommand, Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IPublisher? _publisher;
    private readonly IProjectAccessService? _projectAccessService;

    public CompleteChecklistItemHandler(
        IChecklistItemRepository repository,
        IChecklistRepository checklistRepository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IPublisher? publisher = null,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _checklistRepository = checklistRepository;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _publisher = publisher;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        CompleteChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null || item.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        var checklist = await _checklistRepository.GetByIdAsync(
            item.ChecklistId,
            cancellationToken);

        if (checklist is null || checklist.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        var taskCheck = await ChecklistTaskGuard.EnsureTaskEditableAsync(
            _taskRepository,
            checklist.TaskId,
            cancellationToken,
            _currentUser,
            _projectAccessService);
        if (taskCheck.IsFailure)
            return Result.Failure(taskCheck.Error);

        var existingItems = await _repository.GetByChecklistIdAsync(
            checklist.Id,
            cancellationToken);

        var activeItems = NormalizeActiveItems(existingItems, item);
        bool wasChecklistCompleted = ChecklistTaskGuard.IsChecklistAggregateCompleted(activeItems);

        var result = item.Complete();
        if (result.IsFailure)
            return result;

        bool isChecklistNowCompleted = ChecklistTaskGuard.IsChecklistAggregateCompleted(activeItems);
        if (isChecklistNowCompleted && !checklist.IsCompleted)
        {
            checklist.Complete();
        }

        await _activity.RecordAsync(
            ActivityType.ChecklistChanged,
            checklist.TaskId,
            $"Đã hoàn thành mục '{item.Content}'",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _checklistRepository.RecalculateTaskProgressAsync(
            checklist.TaskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Phương án 1A: Chỉ phát TASK_CHECKLIST_COMPLETED khi trạng thái tổng thể Checklist chuyển Incomplete -> Completed
        if (!wasChecklistCompleted &&
            isChecklistNowCompleted &&
            _publisher is not null &&
            taskCheck.Value is not null &&
            _currentUser?.UserId is Guid actorUserId &&
            actorUserId != Guid.Empty)
        {
            var task = taskCheck.Value;
            await _publisher.Publish(
                new TaskChecklistItemToggledEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    checklist.Title,
                    IsCompleted: true,
                    actorUserId),
                cancellationToken);
        }

        return Result.Success();
    }

    private static List<ChecklistItem> NormalizeActiveItems(
        IReadOnlyList<ChecklistItem>? existingItems,
        ChecklistItem currentItem)
    {
        if (existingItems is null || existingItems.Count == 0)
            return new List<ChecklistItem> { currentItem };

        var list = existingItems.Where(i => !i.IsDeleted).ToList();
        var idx = list.FindIndex(i => i.Id == currentItem.Id);
        if (idx >= 0)
            list[idx] = currentItem;
        else
            list.Add(currentItem);

        return list;
    }
}
