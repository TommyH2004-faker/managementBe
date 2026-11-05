// using EnterpriseTaskManagement.Application.Abstractions.Auditing;
// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Common.Results;
// using EnterpriseTaskManagement.Domain.Common.Results.Errors;
// using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
// using MediatR;

// namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.DeleteCheckList;

// public sealed class DeleteChecklistHandler
//     : IRequestHandler<DeleteChecklistCommand, Result>
// {
//     private readonly IChecklistRepository _repository;
//     private readonly IUnitOfWork _unitOfWork;
//     private readonly IAuditTrail _auditTrail;
//     private readonly IActivityTrail _activityTrail;

//     public DeleteChecklistHandler(
//         IChecklistRepository repository,
//         IUnitOfWork unitOfWork,
//         IAuditTrail auditTrail,
//         IActivityTrail activityTrail)
//     {
//         _repository = repository;
//         _unitOfWork = unitOfWork;
//         _auditTrail = auditTrail;
//         _activityTrail = activityTrail;
//     }

//     public async Task<Result> Handle(
//         DeleteChecklistCommand request,
//         CancellationToken cancellationToken)
//     {
//         var checklist = await _repository.GetByIdAsync(
//             request.Id,
//             cancellationToken);

//         if (checklist is null)
//         {
//             return Result.Failure(CommonErrors.NotFound);
//         }

//         var taskId = checklist.TaskId;
//         var checklistId = checklist.Id;

//         var result = checklist.Delete();

//         if (result.IsFailure)
//         {
//             return result;
//         }

//         var description = $"Checklist {checklistId} was deleted.";

//         await _auditTrail.RecordAsync(
//             module: AuditModule.ProjectManagement,
//             entityType: AuditEntityType.Task,
//             entityId: taskId,
//             action: AuditAction.Delete,
//             description: description,
//             oldValues: new
//             {
//                 ChecklistId = checklistId,
//                 TaskId = taskId
//             },
//             cancellationToken: cancellationToken);

//         await _activityTrail.RecordAsync(
//             activityType: ActivityType.ChecklistChanged,
//             entityId: taskId,
//             title: "Checklist deleted",
//             description: description,
//             cancellationToken: cancellationToken);

//         await _unitOfWork.SaveChangesAsync(cancellationToken);

//         return Result.Success();
//     }
// }
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.DeleteCheckList;

public sealed class DeleteChecklistHandler
    : IRequestHandler<DeleteChecklistCommand, Result>
{
    private readonly IChecklistRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;
    private readonly ITaskItemRepository _taskRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public DeleteChecklistHandler(
        IChecklistRepository repository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail,
        ITaskItemRepository taskRepository,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        DeleteChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        var taskId = checklist.TaskId;
        var checklistId = checklist.Id;

        var result = checklist.Delete();

        if (result.IsFailure)
        {
            return result;
        }

        var description = $"Checklist {checklistId} was deleted.";

        await _auditTrail.RecordAsync(
            module: AuditModule.ProjectManagement,
            entityType: AuditEntityType.Task,
            entityId: taskId,
            action: AuditAction.Delete,
            description: description,
            oldValues: new
            {
                ChecklistId = checklistId,
                TaskId = taskId
            },
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            activityType: ActivityType.ChecklistChanged,
            entityId: taskId,
            title: "Checklist deleted",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var task = await _taskRepository.GetByIdAsync(taskId, cancellationToken);
        if (task is not null && _currentUser.UserId is Guid actorUserId)
        {
            await _publisher.Publish(
                new TaskChecklistChangedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    actorUserId,
                    checklistId.ToString(),
                    "xóa"),
                cancellationToken);
        }

        await _repository.RecalculateTaskProgressAsync(
            taskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}