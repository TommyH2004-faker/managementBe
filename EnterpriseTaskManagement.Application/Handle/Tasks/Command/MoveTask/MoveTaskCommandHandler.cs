
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskMoveEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;

public sealed class MoveTaskCommandHandler
    : IRequestHandler<MoveTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public MoveTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IKanbanColumnRepository columnRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _taskItemRepository = taskItemRepository;
        _audit = audit;
        _activity = activity;
        _columnRepository = columnRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        MoveTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty ||
            request.ColumnId == Guid.Empty ||
            request.Position < 0)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        var column = await _columnRepository.GetByIdAsync(
            request.ColumnId,
            cancellationToken);

        if (column is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        // Map ColumnType -> TaskStatus (đổi tên enum cho khớp thực tế)
        Domain.Enums.TaskManagementEnum.TaskStatus? newStatus = column.ColumnType switch
        {
            ColumnType.Todo       => Domain.Enums.TaskManagementEnum.TaskStatus.Todo,
            ColumnType.InProgress => Domain.Enums.TaskManagementEnum.TaskStatus.InProgress,
            ColumnType.Review     => Domain.Enums.TaskManagementEnum.TaskStatus.Review,
            ColumnType.Done       => Domain.Enums.TaskManagementEnum.TaskStatus.Done,
            _                     => null // Custom: giữ nguyên status
        };
        var before = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (before is null) return Result.Failure(CommonErrors.NotFound);
        var oldColumnId = before.ColumnId;
        var oldStatus = before.Status;
        var task = await _taskItemRepository.ReorderAsync(
            request.ColumnId,
            request.TaskId,
            request.Position,
            newStatus,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }
        if (oldColumnId != request.ColumnId)
        {
            await _audit.RecordAsync(
                AuditModule.ProjectManagement, AuditEntityType.Task, task.Id, AuditAction.ChangeStatus,
                $"Chuyển task '{task.Title}' sang cột '{column.Name}'.",
                new { ColumnId = oldColumnId, Status = oldStatus },
                new { request.ColumnId, task.Status },
                cancellationToken: cancellationToken);
            await _activity.RecordAsync(
                ActivityType.TaskMoved, task.Id, $"Chuyển task sang cột '{column.Name}'",
                $"Trạng thái: {oldStatus} → {task.Status}",
                cancellationToken);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (oldColumnId != request.ColumnId && _currentUser.UserId.HasValue)
        {
            await _publisher.Publish(
                new TaskMovedEvent(task.Id, task.Title, oldStatus, task.Status, column.Name, _currentUser.UserId.Value, task.ProjectId, task.BoardId),
                cancellationToken);

            if (task.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Done &&
                oldStatus != Domain.Enums.TaskManagementEnum.TaskStatus.Done)
            {
                await _publisher.Publish(
                    new TaskCompletedEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        _currentUser.UserId.Value),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}