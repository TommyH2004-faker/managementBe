using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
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
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IPublisher? _publisher;

    public CompleteChecklistItemHandler(
        IChecklistItemRepository repository,
        IChecklistRepository checklistRepository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IPublisher? publisher = null)
    {
        _repository = repository;
        _checklistRepository = checklistRepository;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _publisher = publisher;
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

        var wasCompleted = item.IsCompleted;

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

        // Chỉ phát Notification khi trạng thái thực sự đổi từ chưa hoàn thành -> hoàn thành
        if (!wasCompleted &&
            item.IsCompleted &&
            _publisher is not null &&
            _taskRepository is not null &&
            _currentUser?.UserId is Guid actorUserId &&
            actorUserId != Guid.Empty)
        {
            var task = await _taskRepository.GetByIdAsync(checklist.TaskId, cancellationToken);
            if (task is not null && !task.IsDeleted)
            {
                await _publisher.Publish(
                    new TaskChecklistItemToggledEvent(
                        task.Id,
                        task.ProjectId,
                        task.BoardId,
                        task.Title,
                        item.Content,
                        IsCompleted: true,
                        actorUserId),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}
