using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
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
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public DeleteChecklistHandler(
        IChecklistRepository repository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        DeleteChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null || checklist.IsDeleted)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        var taskCheck = await ChecklistTaskGuard.EnsureTaskEditableAsync(
            _taskRepository,
            checklist.TaskId,
            cancellationToken,
            _currentUser,
            _projectAccessService);
        if (taskCheck.IsFailure)
        {
            return Result.Failure(taskCheck.Error);
        }

        var taskId = checklist.TaskId;
        var checklistId = checklist.Id;

        var result = checklist.Delete();

        if (result.IsFailure)
        {
            return result;
        }

        var description = $"Đã xóa danh sách kiểm tra '{checklist.Title}'.";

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
            title: "Đã xóa danh sách kiểm tra",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _repository.RecalculateTaskProgressAsync(
            taskId,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
