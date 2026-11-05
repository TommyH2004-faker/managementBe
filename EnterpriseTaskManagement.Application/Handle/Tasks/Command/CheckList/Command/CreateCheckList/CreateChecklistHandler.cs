using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;

public sealed class CreateChecklistHandler
    : IRequestHandler<CreateChecklistCommand, Result<Guid>>
{
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;
    private readonly ITaskItemRepository _taskRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public CreateChecklistHandler(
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

    public async Task<Result<Guid>> Handle(
        CreateChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var result = Checklist.Create(
            request.TaskId,
            request.Title);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        var checklist = result.Value;

        await _checklistRepository.AddAsync(
            checklist,
            cancellationToken);

        var description =
            $"Created checklist '{request.Title}' for task {request.TaskId}.";

        await _auditTrail.RecordAsync(
            module: AuditModule.ProjectManagement,
            entityType: AuditEntityType.Task,
            entityId: request.TaskId,
            action: AuditAction.Create,
            description: description,
            newValues: new
            {
                ChecklistId = checklist.Id,
                TaskId = request.TaskId,
                Title = request.Title
            },
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            activityType: ActivityType.ChecklistChanged,
            entityId: request.TaskId,
            title: "Checklist created",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is not null && _currentUser.UserId is Guid actorUserId)
        {
            await _publisher.Publish(
                new TaskChecklistChangedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    actorUserId,
                    request.Title,
                    "tạo"),
                cancellationToken);
        }

        return Result.Success(checklist.Id);
    }
}