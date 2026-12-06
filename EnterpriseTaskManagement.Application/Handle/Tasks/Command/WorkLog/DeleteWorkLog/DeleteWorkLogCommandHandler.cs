using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.WorkLog.DeleteWorkLog;

public sealed record DeleteWorkLogCommand(Guid WorkLogId) : IRequest<Result>;

public sealed class DeleteWorkLogCommandHandler : IRequestHandler<DeleteWorkLogCommand, Result>
{
    private readonly IWorkLogRepository _workLogRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProjectAccessService? _projectAccessService;

    public DeleteWorkLogCommandHandler(
        IWorkLogRepository workLogRepository,
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        IProjectAccessService? projectAccessService = null)
    {
        _workLogRepository = workLogRepository;
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(DeleteWorkLogCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var workLog = await _workLogRepository.GetByIdAsync(request.WorkLogId, cancellationToken);
        if (workLog is null)
            return Result.Failure(CommonErrors.NotFound);

        var task = await _taskItemRepository.GetByIdAsync(workLog.TaskId, cancellationToken);
        if (task is null)
            return Result.Failure(CommonErrors.NotFound);

        var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
        bool isOwner = workLog.EmployeeId == currentUserId.Value;
        bool isManager = project != null &&
                         (project.ManagerId == currentUserId.Value ||
                          (_projectAccessService is not null &&
                           await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId.Value, cancellationToken)));
        bool isAdmin = _currentUser.IsAdmin;

        if (!isOwner && !isManager && !isAdmin)
            return Result.Failure(CommonErrors.Forbidden);

        await _workLogRepository.DeleteAsync(workLog, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            task.Id,
            AuditAction.Delete,
            $"Xóa nhật ký {workLog.Hours} giờ làm việc của task '{task.Title}'.",
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.TaskUpdated,
            task.Id,
            $"Đã xóa bản ghi giờ làm việc: {workLog.Hours}h",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
