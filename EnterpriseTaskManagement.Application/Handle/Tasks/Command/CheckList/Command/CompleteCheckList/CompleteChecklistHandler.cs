using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CompleteCheckList;

public sealed class CompleteChecklistHandler
    : IRequestHandler<CompleteChecklistCommand, Result>
{
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;
    private readonly ITaskItemRepository _taskRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public CompleteChecklistHandler(
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail,
        ITaskItemRepository taskRepository,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        CompleteChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _checklistRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        var result = checklist.Complete();

        if (result.IsFailure)
        {
            return result;
        }

        var description = $"Checklist {checklist.Id} was completed.";

        await _auditTrail.RecordAsync(
            module: AuditModule.ProjectManagement,
            entityType: AuditEntityType.Task,
            entityId: checklist.TaskId,
            action: AuditAction.ChangeStatus,
            description: description,
            oldValues: new
            {
                ChecklistId = checklist.Id,
                Status = "Incomplete"
            },
            newValues: new
            {
                ChecklistId = checklist.Id,
                Status = "Completed"
            },
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            activityType: ActivityType.ChecklistChanged,
            entityId: checklist.TaskId,
            title: "Checklist completed",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var task = await _taskRepository.GetByIdAsync(checklist.TaskId, cancellationToken);
        if (task is not null && _currentUser.UserId is Guid actorUserId)
        {
            await _publisher.Publish(
                new TaskChecklistChangedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    actorUserId,
                    checklist.Id.ToString(),
                    "hoàn tất"),
                cancellationToken);
        }

        return Result.Success();
    }
}