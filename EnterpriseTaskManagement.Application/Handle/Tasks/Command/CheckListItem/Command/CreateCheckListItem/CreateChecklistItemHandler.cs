// using EnterpriseTaskManagement.Application.Abstractions.Auditing;
// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Common.Results;
// using EnterpriseTaskManagement.Domain.Common.Results.Errors;
// using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
// using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
// using MediatR;

// namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CreateCheckListItem;

// public sealed class CreateChecklistItemHandler
//     : IRequestHandler<CreateChecklistItemCommand, Result<Guid>>
// {
//     private readonly IChecklistItemRepository _repository;
//     private readonly IChecklistRepository _checklistRepository;
//     private readonly IUnitOfWork _unitOfWork;
//     private readonly IAuditTrail _auditTrail;
//     private readonly IActivityTrail _activityTrail;

//     public CreateChecklistItemHandler(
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

//     public async Task<Result<Guid>> Handle(
//         CreateChecklistItemCommand request,
//         CancellationToken cancellationToken)
//     {
//         var checklist = await _checklistRepository.GetByIdAsync(
//             request.ChecklistId,
//             cancellationToken);

//         if (checklist is null)
//         {
//             return Result.Failure<Guid>(CommonErrors.NotFound);
//         }

//         var result = ChecklistItem.Create(
//             request.ChecklistId,
//             request.Content,
//             request.OrderIndex);

//         if (result.IsFailure)
//         {
//             return Result.Failure<Guid>(result.Error);
//         }

//         var item = result.Value;

//         await _repository.AddAsync(item, cancellationToken);

//         var description =
//             $"Added checklist item to checklist {request.ChecklistId}: {request.Content}";

//         await _auditTrail.RecordAsync(
//             module: AuditModule.ProjectManagement,
//             entityType: AuditEntityType.Task,
//             entityId: checklist.TaskId,
//             action: AuditAction.Create,
//             description: description,
//             newValues: new
//             {
//                 ChecklistId = request.ChecklistId,
//                 ChecklistItemId = item.Id,
//                 Content = request.Content,
//                 OrderIndex = request.OrderIndex
//             },
//             cancellationToken: cancellationToken);

//         await _activityTrail.RecordAsync(
//             activityType: ActivityType.ChecklistChanged,
//             entityId: checklist.TaskId,
//             title: "Checklist item created",
//             description: description,
//             cancellationToken: cancellationToken);

//         await _unitOfWork.SaveChangesAsync(cancellationToken);

//         return Result.Success(item.Id);
//     }
// }
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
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

    public CreateChecklistItemHandler(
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

    public async Task<Result<Guid>> Handle(
        CreateChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _checklistRepository.GetByIdAsync(
            request.ChecklistId,
            cancellationToken);

        if (checklist is null)
        {
            return Result.Failure<Guid>(CommonErrors.NotFound);
        }

        var result = ChecklistItem.Create(
            request.ChecklistId,
            request.Content,
            request.OrderIndex);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        var item = result.Value;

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

        // Lưu Item mới trước để phép tính Progress nhìn thấy Item vừa tạo.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _checklistRepository.RecalculateTaskProgressAsync(
            checklist.TaskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(item.Id);
    }
}