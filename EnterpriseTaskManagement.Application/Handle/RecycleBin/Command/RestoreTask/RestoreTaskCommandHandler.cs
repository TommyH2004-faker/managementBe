using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Services;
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
    private readonly IUnitOfWork? _unitOfWork;
    private readonly IKanbanColumnRepository? _columnRepository;
    private readonly IWipLimitChecker? _wipLimitChecker;
    private readonly IColumnConcurrencyGuard? _concurrencyGuard;

    public RestoreTaskCommandHandler(
        IRecycleBinRepository recycleBinRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork? unitOfWork = null,
        IKanbanColumnRepository? columnRepository = null,
        IWipLimitChecker? wipLimitChecker = null,
        IColumnConcurrencyGuard? concurrencyGuard = null)
    {
        _recycleBinRepository = recycleBinRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _columnRepository = columnRepository;
        _wipLimitChecker = wipLimitChecker;
        _concurrencyGuard = concurrencyGuard;
    }

    public async Task<Result> Handle(RestoreTaskCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var initialTask = await _recycleBinRepository.GetDeletedTaskByIdAsync(request.TaskId, cancellationToken);
        if (initialTask is null)
            return Result.Failure(CommonErrors.NotFound);

        async Task<Result> ExecuteRestoreAsync(CancellationToken ct)
        {
            var task = await _recycleBinRepository.GetDeletedTaskByIdAsync(request.TaskId, ct);
            if (task is null)
                return Result.Failure(CommonErrors.NotFound);

            var isParentDeleted = await _recycleBinRepository.IsParentProjectDeletedAsync(task.ProjectId, ct);
            if (isParentDeleted)
            {
                return Result.Failure(new Error(
                    "RecycleBin.ProjectIsDeleted",
                    "Không thể khôi phục công việc vì dự án chứa công việc này đang nằm trong thùng rác. Vui lòng khôi phục dự án trước.",
                    ErrorType.Validation));
            }

            var project = await _recycleBinRepository.GetDeletedProjectByIdAsync(task.ProjectId, ct);
            bool isAdmin = _currentUser.IsAdmin;
            bool isManager = project is not null && await _recycleBinRepository.CanUserManageProjectAsync(
                project,
                currentUserId.Value,
                ct);

            if (!isAdmin && !isManager)
                return Result.Failure(CommonErrors.Forbidden);

            // Kiểm tra WIP Limit của cột đích trong khóa dòng (TH2)
            if (_columnRepository is not null && _wipLimitChecker is not null)
            {
                var column = await _columnRepository.GetByIdAsync(task.ColumnId, ct);
                if (column is not null)
                {
                    var wipResult = await _wipLimitChecker.EnsureCanAddAsync(
                        column,
                        additionalCount: 1,
                        excludeTaskId: task.Id,
                        cancellationToken: ct);
                    if (wipResult.IsFailure)
                        return wipResult;
                }
            }

            await _recycleBinRepository.RestoreTaskAsync(task, ct);

            await _audit.RecordAsync(
                AuditModule.ProjectManagement,
                AuditEntityType.Task,
                task.Id,
                AuditAction.Update,
                $"Khôi phục công việc '{task.Title}' từ thùng rác.",
                cancellationToken: ct);

            await _activity.RecordAsync(
                ActivityType.TaskUpdated,
                task.Id,
                $"Đã khôi phục công việc '{task.Title}' từ thùng rác",
                cancellationToken: ct);

            if (_unitOfWork is not null)
            {
                await _unitOfWork.SaveChangesAsync(ct);
            }

            return Result.Success();
        }

        if (_concurrencyGuard is not null)
        {
            return await _concurrencyGuard.ExecuteWithColumnLocksAsync(
                new[] { initialTask.ColumnId },
                ExecuteRestoreAsync,
                cancellationToken);
        }

        return await ExecuteRestoreAsync(cancellationToken);
    }
}
