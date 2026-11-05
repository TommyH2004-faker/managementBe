// using EnterpriseTaskManagement.Application.Abstractions.Auditing;
// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Common.Results;
// using EnterpriseTaskManagement.Domain.Common.Results.Errors;
// using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
// using MediatR;

// namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.DeleteCheckListItem;

// public sealed class DeleteChecklistItemHandler
//     : IRequestHandler<DeleteChecklistItemCommand, Result>
// {
//     private readonly IChecklistItemRepository _repository;
//     private readonly IChecklistRepository _checklistRepository;
//     private readonly IUnitOfWork _unitOfWork;
//     private readonly IAuditTrail _auditTrail;
//     private readonly IActivityTrail _activityTrail;

//     public DeleteChecklistItemHandler(
//         IChecklistItemRepository repository,
//         IChecklistRepository checklistRepository,
//         IUnitOfWork unitOfWork,
//         IAuditTrail auditTrail,
//         IActivityTrail activityTrail)
//     {
//         _repository = repository;
//         _checklistRepository = checklistRepository;
//         _unitOfWork = unitOfWork;
//         _auditTrail = auditTrail;
//         _activityTrail = activityTrail;
//     }

//     public async Task<Result> Handle(
//         DeleteChecklistItemCommand request,
//         CancellationToken cancellationToken)
//     {
//         var item = await _repository.GetByIdAsync(
//             request.Id,
//             cancellationToken);

//         if (item is null)
//         {
//             return Result.Failure(CommonErrors.NotFound);
//         }

//         var checklist = await _checklistRepository.GetByIdAsync(
//             item.ChecklistId,
//             cancellationToken);

//         if (checklist is null)
//         {
//             return Result.Failure(CommonErrors.NotFound);
//         }

//         var itemId = item.Id;
//         var checklistId = checklist.Id;
//         var taskId = checklist.TaskId;

//         var result = item.Delete();

//         if (result.IsFailure)
//         {
//             return result;
//         }

//         var description =
//             $"Deleted checklist item {itemId} from checklist {checklistId}.";

//         await _auditTrail.RecordAsync(
//             module: AuditModule.ProjectManagement,
//             entityType: AuditEntityType.Task,
//             entityId: taskId,
//             action: AuditAction.Delete,
//             description: description,
//             oldValues: new
//             {
//                 ChecklistId = checklistId,
//                 ChecklistItemId = itemId
//             },
//             cancellationToken: cancellationToken);

//         await _activityTrail.RecordAsync(
//             activityType: ActivityType.ChecklistChanged,
//             entityId: taskId,
//             title: "Checklist item deleted",
//             description: description,
//             cancellationToken: cancellationToken);

//         await _unitOfWork.SaveChangesAsync(cancellationToken);

//         return Result.Success();
//     }
// }
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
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

    public DeleteChecklistItemHandler(
        IChecklistItemRepository repository,
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail)
    {
        _repository = repository;
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
    }

    public async Task<Result> Handle(
        DeleteChecklistItemCommand request,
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

        var itemId = item.Id;
        var checklistId = checklist.Id;
        var taskId = checklist.TaskId;

        var result = item.Delete();

        if (result.IsFailure)
        {
            return result;
        }

        var description =
            $"Deleted checklist item {itemId} from checklist {checklistId}.";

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
            title: "Checklist item deleted",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _checklistRepository.RecalculateTaskProgressAsync(
            taskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}