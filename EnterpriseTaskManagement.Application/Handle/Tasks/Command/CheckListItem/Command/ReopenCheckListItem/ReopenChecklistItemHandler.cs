// using EnterpriseTaskManagement.Application.Abstractions.Auditing;
// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Common.Results;
// using EnterpriseTaskManagement.Domain.Common.Results.Errors;
// using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
// using MediatR;

// namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ReopenCheckListItem;

// public sealed class ReopenChecklistItemHandler
//     : IRequestHandler<ReopenChecklistItemCommand, Result>
// {
//     private readonly IChecklistItemRepository _repository;
//     private readonly IChecklistRepository _checklistRepository;
//     private readonly IUnitOfWork _unitOfWork;
//     private readonly IAuditTrail _auditTrail;
//     private readonly IActivityTrail _activityTrail;

//     public ReopenChecklistItemHandler(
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
//         ReopenChecklistItemCommand request,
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

//         var result = item.Reopen();

//         if (result.IsFailure)
//         {
//             return result;
//         }

//         var description =
//             $"Reopened checklist item {item.Id} in checklist {checklist.Id}.";

//         await _auditTrail.RecordAsync(
//             module: AuditModule.ProjectManagement,
//             entityType: AuditEntityType.Task,
//             entityId: checklist.TaskId,
//             action: AuditAction.ChangeStatus,
//             description: description,
//             oldValues: new
//             {
//                 ChecklistId = checklist.Id,
//                 ChecklistItemId = item.Id,
//                 Status = "Completed"
//             },
//             newValues: new
//             {
//                 ChecklistId = checklist.Id,
//                 ChecklistItemId = item.Id,
//                 Status = "Reopened"
//             },
//             cancellationToken: cancellationToken);

//         await _activityTrail.RecordAsync(
//             activityType: ActivityType.ChecklistChanged,
//             entityId: checklist.TaskId,
//             title: "Checklist item reopened",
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

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ReopenCheckListItem;

public sealed class ReopenChecklistItemHandler
    : IRequestHandler<ReopenChecklistItemCommand, Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;

    public ReopenChecklistItemHandler(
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
            title: "Checklist item reopened",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _checklistRepository.RecalculateTaskProgressAsync(
            checklist.TaskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}