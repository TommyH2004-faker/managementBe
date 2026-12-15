using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.UpdateCheckListItem;

public sealed class UpdateChecklistItemHandler
    : IRequestHandler<UpdateChecklistItemCommand, Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IChecklistRepository? _checklistRepository;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly IActivityTrail? _activityTrail;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public UpdateChecklistItemHandler(
        IChecklistItemRepository repository,
        IUnitOfWork unitOfWork,
        IChecklistRepository? checklistRepository = null,
        ITaskItemRepository? taskRepository = null,
        IActivityTrail? activityTrail = null,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _checklistRepository = checklistRepository;
        _taskRepository = taskRepository;
        _activityTrail = activityTrail;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        UpdateChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null || item.IsDeleted)
            return Result.Failure(CommonErrors.NotFound);

        Guid? taskId = null;
        if (_checklistRepository is not null)
        {
            var checklist = await _checklistRepository.GetByIdAsync(item.ChecklistId, cancellationToken);
            if (checklist is null || checklist.IsDeleted)
                return Result.Failure(CommonErrors.NotFound);

            taskId = checklist.TaskId;
            var taskCheck = await ChecklistTaskGuard.EnsureTaskEditableAsync(
                _taskRepository,
                checklist.TaskId,
                cancellationToken,
                _currentUser,
                _projectAccessService);
            if (taskCheck.IsFailure)
                return Result.Failure(taskCheck.Error);
        }

        var result = item.UpdateContent(request.Content);

        if (result.IsFailure)
            return result;

        if (_activityTrail is not null && taskId.HasValue)
        {
            await _activityTrail.RecordAsync(
                ActivityType.ChecklistChanged,
                taskId.Value,
                $"Đã cập nhật mục '{item.Content}'",
                cancellationToken: cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
