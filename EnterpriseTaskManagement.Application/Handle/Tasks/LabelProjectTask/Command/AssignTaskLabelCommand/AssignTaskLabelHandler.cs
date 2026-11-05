
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.AssignTaskLabelCommand;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.AssignTaskLabel;

public sealed class AssignTaskLabelHandler
    : IRequestHandler<AssignTaskLabelCommand, Result<Guid>>
{
    private readonly ITaskItemRepository _taskRepository;
    private readonly IActivityTrail _activity;
    private readonly ILabelRepository _labelRepository;
    private readonly ITaskLabelRepository _taskLabelRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public AssignTaskLabelHandler(
        ITaskItemRepository taskRepository,
        IActivityTrail activity,
        ILabelRepository labelRepository,
        ITaskLabelRepository taskLabelRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _taskRepository = taskRepository;
        _activity = activity;
        _labelRepository = labelRepository;
        _taskLabelRepository = taskLabelRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result<Guid>> Handle(
        AssignTaskLabelCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate request.
        if (request.TaskId == Guid.Empty ||
            request.LabelId == Guid.Empty)
        {
            return Result.Failure<Guid>(
                CommonErrors.Validation);
        }

        // 2. Kiểm tra task.
        var task = await _taskRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure<Guid>(
                CommonErrors.NotFound);
        }

        // 3. Kiểm tra label.
        var label = await _labelRepository.GetByIdAsync(
            request.LabelId,
            cancellationToken);

        if (label is null || !label.IsActive)
        {
            return Result.Failure<Guid>(
                CommonErrors.NotFound);
        }

        // 4. Đảm bảo label thuộc cùng project với task.
        if (label.ProjectId != task.ProjectId)
        {
            return Result.Failure<Guid>(
                CommonErrors.Validation);
        }

        // 5. Kiểm tra quan hệ task-label đã tồn tại.
        var existing = await _taskLabelRepository
            .GetByTaskAndLabelAsync(
                request.TaskId,
                request.LabelId,
                cancellationToken);

        if (existing is not null)
        {
            // Đã gắn nhãn và đang hoạt động.
            // Không ghi Activity trùng.
            if (existing.IsActive)
            {
                return Result.Success(existing.Id);
            }

            // Khôi phục quan hệ task-label đã bị xóa mềm.
            var restoreResult = existing.Restore();

            if (restoreResult.IsFailure)
            {
                return Result.Failure<Guid>(
                    restoreResult.Error);
            }

            await _activity.RecordAsync(
                ActivityType.LabelChanged,
                request.TaskId,
                $"Đã khôi phục nhãn '{label.Name}' cho task '{task.Title}'.",
                cancellationToken: cancellationToken);

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            await PublishLabelEventAsync(task, label.Name, false, cancellationToken);

            return Result.Success(existing.Id);
        }

        // 6. Tạo quan hệ task-label mới.
        var createResult = TaskLabel.Create(
            request.TaskId,
            request.LabelId);

        if (createResult.IsFailure)
        {
            return Result.Failure<Guid>(
                createResult.Error);
        }

        var taskLabel = createResult.Value;

        await _taskLabelRepository.AddAsync(
            taskLabel,
            cancellationToken);

        // 7. Ghi nhận hoạt động gắn nhãn.
        await _activity.RecordAsync(
            ActivityType.LabelChanged,
            request.TaskId,
            $"Đã gắn nhãn '{label.Name}' cho task '{task.Title}'.",
            cancellationToken: cancellationToken);

        // 8. Lưu thay đổi.
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        await PublishLabelEventAsync(task, label.Name, false, cancellationToken);

        return Result.Success(taskLabel.Id);
    }

    private async Task PublishLabelEventAsync(
        Domain.Entities.TaskManagement.TaskItem task,
        string labelName,
        bool removed,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid actorUserId)
            return;

        await _publisher.Publish(
            new TaskLabelChangedEvent(
                task.Id,
                task.ProjectId,
                task.BoardId,
                task.Title,
                actorUserId,
                labelName,
                removed),
            cancellationToken);
    }
}
