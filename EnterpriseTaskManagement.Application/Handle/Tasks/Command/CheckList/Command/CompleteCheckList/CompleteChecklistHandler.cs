using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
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
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public CompleteChecklistHandler(
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        CompleteChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _checklistRepository.GetByIdAsync(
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

        var result = checklist.Complete();

        if (result.IsFailure)
        {
            return result;
        }

        var description = $"Đã hoàn thành danh sách kiểm tra '{checklist.Title}'.";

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
            title: "Đã hoàn thành danh sách kiểm tra",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
