using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.DeleteCheckListItem;

public sealed class DeleteChecklistItemHandler
    : IRequestHandler<DeleteChecklistItemCommand, Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IPublisher? _publisher;
    private readonly IProjectAccessService? _projectAccessService;

    public DeleteChecklistItemHandler(
        IChecklistItemRepository repository,
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IPublisher? publisher = null,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _publisher = publisher;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        DeleteChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null || item.IsDeleted)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        var checklist = await _checklistRepository.GetByIdAsync(
            item.ChecklistId,
            cancellationToken);

        if (checklist is null || checklist.IsDeleted)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        var taskCheck = await ChecklistTaskGuard.EnsureTaskEditableAsync(
            _taskRepository,
            checklist.TaskId,
            cancellationToken,
            _currentUser,
            _projectAccessService);
        if (taskCheck.IsFailure)
        {
            return Result.Failure(taskCheck.Error);
        }

        var existingItems = await _repository.GetByChecklistIdAsync(
            checklist.Id,
            cancellationToken);
        bool wasChecklistCompleted = existingItems is not null &&
            ChecklistTaskGuard.IsChecklistAggregateCompleted(existingItems);

        var itemId = item.Id;
        var checklistId = checklist.Id;
        var taskId = checklist.TaskId;

        var result = item.Delete();

        if (result.IsFailure)
        {
            return result;
        }

        var remainingItems = existingItems?
            .Where(i => !i.IsDeleted && i.Id != itemId)
            .ToList();
        bool isChecklistNowCompleted = remainingItems is not null &&
            ChecklistTaskGuard.IsChecklistAggregateCompleted(remainingItems);

        if (isChecklistNowCompleted && !checklist.IsCompleted)
            checklist.Complete();
        else if (!isChecklistNowCompleted && checklist.IsCompleted)
            checklist.Reopen();

        var description =
            $"Đã xóa mục '{item.Content}' khỏi danh sách kiểm tra '{checklist.Title}'.";

        await _auditTrail.RecordAsync(
            module: AuditModule.ProjectManagement,
            entityType: AuditEntityType.Task,
            entityId: taskId,
            action: AuditAction.Delete,
            description: description,
            oldValues: new
            {
                ChecklistId = checklistId,
                ChecklistItemId = itemId
            },
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            activityType: ActivityType.ChecklistChanged,
            entityId: taskId,
            title: "Đã xóa mục kiểm tra",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _checklistRepository.RecalculateTaskProgressAsync(
            taskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Chỉ phát thông báo nếu việc xóa mục còn sót cuối cùng làm trạng thái tổng thể chuyển Incomplete -> Completed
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
}
