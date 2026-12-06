using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.RestoreTask;

public sealed record RestoreTaskCommand(Guid TaskId) : IRequest<Result>;

public sealed class RestoreTaskCommandHandler : IRequestHandler<RestoreTaskCommand, Result>
{
    private readonly IRecycleBinRepository _recycleBinRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;

    public RestoreTaskCommandHandler(
        IRecycleBinRepository recycleBinRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity)
    {
        _recycleBinRepository = recycleBinRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
    }

    public async Task<Result> Handle(RestoreTaskCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var task = await _recycleBinRepository.GetDeletedTaskByIdAsync(request.TaskId, cancellationToken);
        if (task is null)
            return Result.Failure(CommonErrors.NotFound);

        var isParentDeleted = await _recycleBinRepository.IsParentProjectDeletedAsync(task.ProjectId, cancellationToken);
        if (isParentDeleted)
        {
            return Result.Failure(new Error("RecycleBin.ProjectIsDeleted", "Không thể khôi phục công việc vì dự án chứa công việc này đang nằm trong thùng rác. Vui lòng khôi phục dự án trước.", ErrorType.Validation));
        }

        var project = await _recycleBinRepository.GetDeletedProjectByIdAsync(task.ProjectId, cancellationToken);
        bool isAdmin = _currentUser.IsAdmin;
        bool isManager = project != null && project.ManagerId == currentUserId.Value;

        if (!isAdmin && !isManager)
            return Result.Failure(CommonErrors.Forbidden);

        await _recycleBinRepository.RestoreTaskAsync(task, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            task.Id,
            AuditAction.Update,
            $"Khôi phục công việc '{task.Title}' từ thùng rác.",
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.TaskUpdated,
            task.Id,
            $"Đã khôi phục công việc '{task.Title}' từ thùng rác",
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
