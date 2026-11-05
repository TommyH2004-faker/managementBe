using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
public sealed class UpdateTaskCommandHandler
    : IRequestHandler<UpdateTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public UpdateTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _taskItemRepository = taskItemRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        UpdateTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
            return Result.Failure(CommonErrors.NotFound);
        var oldValues = new { task.Title, task.Description, task.Priority, task.StartDate, task.DueDate };
        var updateResult = task.Update(
            request.Title,
            request.Description);

        if (updateResult.IsFailure)
            return updateResult;

        var priorityResult = task.ChangePriority(
            request.Priority);

        if (priorityResult.IsFailure)
            return priorityResult;

        var scheduleResult = task.SetSchedule(
            request.StartDate,
            request.DueDate);

        if (scheduleResult.IsFailure)
            return scheduleResult;
        await _audit.RecordAsync(
        AuditModule.ProjectManagement, AuditEntityType.Task, task.Id, AuditAction.Update,
        $"Cập nhật task '{task.Title}'.",
        oldValues,
        new { request.Title, request.Description, request.Priority, request.StartDate, request.DueDate },
        cancellationToken: cancellationToken);
        await _activity.RecordAsync(
        ActivityType.TaskUpdated, task.Id, "Đã cập nhật task",
        oldValues.DueDate != request.DueDate
            ? $"Hạn chót: {oldValues.DueDate:dd/MM/yyyy} → {request.DueDate:dd/MM/yyyy}"
            : null,
        cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        if (_currentUser.UserId is Guid actorUserId && actorUserId != Guid.Empty)
        {
            var changedFields = new List<string>();
            if (!string.Equals(oldValues.Title, task.Title, StringComparison.Ordinal))
                changedFields.Add("tiêu đề");
            if (!string.Equals(oldValues.Description, task.Description, StringComparison.Ordinal))
                changedFields.Add("mô tả");
            if (oldValues.Priority != task.Priority)
                changedFields.Add("độ ưu tiên");
            if (oldValues.StartDate != task.StartDate)
                changedFields.Add("ngày bắt đầu");
            if (oldValues.DueDate != task.DueDate)
                changedFields.Add("hạn chót");

            if (changedFields.Count > 0)
            {
                await _publisher.Publish(
                    new TaskUpdatedEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        actorUserId,
                        changedFields,
                        string.Join(", ", changedFields)),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}