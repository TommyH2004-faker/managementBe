// using EnterpriseTaskManagement.Application.Abstractions.Auditing;
// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Common.Results;
// using EnterpriseTaskManagement.Domain.Common.Results.Errors;
// using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
// using MediatR;

// namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CompleteCheckListItem;

//     public sealed class CompleteChecklistItemHandler
//     : IRequestHandler<CompleteChecklistItemCommand, Result>
// {
//     private readonly IChecklistItemRepository _repository;
//     private readonly IChecklistRepository _checklistRepository;   
//     private readonly IActivityTrail _activity;                   
//     private readonly IUnitOfWork _unitOfWork;

//     public CompleteChecklistItemHandler(
//         IChecklistItemRepository repository,
//         IChecklistRepository checklistRepository,              
//         IActivityTrail activity,                                
//         IUnitOfWork unitOfWork)
//     {
//         _repository = repository;
//         _checklistRepository = checklistRepository;
//         _activity = activity;
//         _unitOfWork = unitOfWork;
//     }

//     public async Task<Result> Handle(CompleteChecklistItemCommand request, CancellationToken cancellationToken)
//     {
//         var item = await _repository.GetByIdAsync(request.Id, cancellationToken);
//         if (item is null)
//             return Result.Failure(CommonErrors.NotFound);

//         var result = item.Complete();
//         if (result.IsFailure)
//             return result;

//         // ===== THÊM ĐOẠN NÀY =====
//         var checklist = await _checklistRepository.GetByIdAsync(item.ChecklistId, cancellationToken);
//         if (checklist is not null)
//         {
//             await _activity.RecordAsync(
//                 ActivityType.ChecklistChanged, checklist.TaskId,
//                 $"Đã hoàn thành mục '{item.Content}'",
//                 cancellationToken: cancellationToken);
//         }
//         // =========================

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

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CompleteCheckListItem;

public sealed class CompleteChecklistItemHandler
    : IRequestHandler<CompleteChecklistItemCommand, Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IChecklistRepository _checklistRepository;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteChecklistItemHandler(
        IChecklistItemRepository repository,
        IChecklistRepository checklistRepository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _checklistRepository = checklistRepository;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        CompleteChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = item.Complete();

        if (result.IsFailure)
            return result;

        var checklist = await _checklistRepository.GetByIdAsync(
            item.ChecklistId,
            cancellationToken);

        if (checklist is null)
            return Result.Failure(CommonErrors.NotFound);

        await _activity.RecordAsync(
            ActivityType.ChecklistChanged,
            checklist.TaskId,
            $"Đã hoàn thành mục '{item.Content}'",
            cancellationToken: cancellationToken);

        // Lưu trạng thái ChecklistItem trước.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Tính lại Progress của Task và Parent Task.
        await _checklistRepository.RecalculateTaskProgressAsync(
            checklist.TaskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}