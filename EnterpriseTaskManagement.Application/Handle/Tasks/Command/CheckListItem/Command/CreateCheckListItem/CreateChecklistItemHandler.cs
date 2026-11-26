using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CreateCheckListItem;

public sealed class CreateChecklistItemHandler
    : IRequestHandler<CreateChecklistItemCommand, Result<Guid>>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IPublisher? _publisher;

    public CreateChecklistItemHandler(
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

    public async Task<Result<Guid>> Handle(
        CreateChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _checklistRepository.GetByIdAsync(
            request.ChecklistId,
            cancellationToken);

        if (checklist is null || checklist.IsDeleted)
        {
            return Result.Failure<Guid>(CommonErrors.NotFound);
        }

        var taskCheck = await ChecklistTaskGuard.EnsureTaskEditableAsync(
            _taskRepository,
            checklist.TaskId,
            cancellationToken);
        if (taskCheck.IsFailure)
        {
            return Result.Failure<Guid>(taskCheck.Error);
        }

        var existingItems = await _repository.GetByChecklistIdAsync(
            checklist.Id,
            cancellationToken);
        bool wasChecklistCompleted = existingItems is not null &&
            ChecklistTaskGuard.IsChecklistAggregateCompleted(existingItems);

        var result = ChecklistItem.Create(
            request.ChecklistId,
            request.Content,
            request.OrderIndex);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        var item = result.Value;

        if (checklist.IsCompleted)
        {
            checklist.Reopen();
        }

        await _repository.AddAsync(
            item,
            cancellationToken);

        var description =
            $"Added checklist item to checklist {request.ChecklistId}: {request.Content}";

        await _auditTrail.RecordAsync(
            module: AuditModule.ProjectManagement,
            entityType: AuditEntityType.Task,
            entityId: checklist.TaskId,
            action: AuditAction.Create,
            description: description,
            newValues: new
            {
                ChecklistId = request.ChecklistId,
                ChecklistItemId = item.Id,
                Content = request.Content,
                OrderIndex = request.OrderIndex
            },
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            activityType: ActivityType.ChecklistChanged,
            entityId: checklist.TaskId,
            title: "Checklist item created",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _checklistRepository.RecalculateTaskProgressAsync(
            checklist.TaskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Nếu trước đó toàn bộ Checklist đã hoàn thành, thêm mục mới chưa tick làm trạng thái tổng thể chuyển Completed -> Incomplete
        if (wasChecklistCompleted &&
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
                    IsCompleted: false,
                    actorUserId),
                cancellationToken);
        }

        return Result.Success(item.Id);
    }
}
