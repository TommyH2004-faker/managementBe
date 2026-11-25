using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ReopenCheckListItem;

public sealed class ReopenChecklistItemHandler
    : IRequestHandler<ReopenChecklistItemCommand, Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IPublisher? _publisher;

    public ReopenChecklistItemHandler(
        IChecklistItemRepository repository,
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IPublisher? publisher = null)
    {
        _repository = repository;
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        ReopenChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        var checklist = await _checklistRepository.GetByIdAsync(
            item.ChecklistId,
            cancellationToken);

        if (checklist is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        var wasCompleted = item.IsCompleted;

        var result = item.Reopen();

        if (result.IsFailure)
        {
            return result;
        }

        var description =
            $"Reopened checklist item {item.Id} in checklist {checklist.Id}.";

        await _auditTrail.RecordAsync(
            module: AuditModule.ProjectManagement,
            entityType: AuditEntityType.Task,
            entityId: checklist.TaskId,
            action: AuditAction.ChangeStatus,
            description: description,
            oldValues: new
            {
                ChecklistId = checklist.Id,
                ChecklistItemId = item.Id,
                Status = "Completed"
            },
            newValues: new
            {
                ChecklistId = checklist.Id,
                ChecklistItemId = item.Id,
                Status = "Reopened"
            },
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            activityType: ActivityType.ChecklistChanged,
            entityId: checklist.TaskId,
            title: $"Đã bỏ hoàn thành mục '{item.Content}'",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _checklistRepository.RecalculateTaskProgressAsync(
            checklist.TaskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Chỉ phát Notification khi trạng thái thực sự đổi từ hoàn thành -> bỏ hoàn thành
        if (wasCompleted &&
            !item.IsCompleted &&
            _publisher is not null &&
            _taskRepository is not null &&
            _currentUser?.UserId is Guid actorUserId &&
            actorUserId != Guid.Empty)
        {
            var task = await _taskRepository.GetByIdAsync(checklist.TaskId, cancellationToken);
            if (task is not null && !task.IsDeleted)
            {
                await _publisher.Publish(
                    new TaskChecklistItemToggledEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        item.Content,
                        IsCompleted: false,
                        actorUserId),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}
