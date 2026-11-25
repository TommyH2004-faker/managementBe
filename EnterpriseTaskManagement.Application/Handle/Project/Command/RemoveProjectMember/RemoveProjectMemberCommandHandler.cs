using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;

public sealed class RemoveProjectMemberCommandHandler
    : IRequestHandler<RemoveProjectMemberCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskAssignmentRepository _taskAssignmentRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ITaskWatcherRepository? _taskWatcherRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public RemoveProjectMemberCommandHandler(
        IProjectRepository projectRepository,
        ITaskAssignmentRepository taskAssignmentRepository,
        ITaskItemRepository taskItemRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher,
        ITaskWatcherRepository? taskWatcherRepository = null)
    {
        _projectRepository = projectRepository;
        _taskAssignmentRepository = taskAssignmentRepository;
        _taskItemRepository = taskItemRepository;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
        _taskWatcherRepository = taskWatcherRepository;
    }

    public async Task<Result> Handle(
        RemoveProjectMemberCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 0. Check Authentication
        // ============================================================

        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Unauthorized);
        }

        // ============================================================
        // 1. Check Project
        // ============================================================

        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null || project.IsDeleted)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        // ============================================================
        // 1.1. Check Authorization: Chỉ Admin hoặc Quản lý dự án (PM)
        // ============================================================

        bool isManager = project.ManagerId == actorUserId;
        bool isAdmin = _currentUser.IsAdmin;

        if (!isManager && !isAdmin)
        {
            return Result.Failure(new Error(
                "ProjectMember.RemoveForbidden",
                "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền gỡ thành viên khỏi dự án.",
                ErrorType.Forbidden));
        }

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ManageMembers, isAdminOrManager: true);
        if (guardResult.IsFailure)
            return guardResult;

        // ============================================================
        // 1.2. Không cho phép gỡ Quản lý dự án khỏi dự án
        // ============================================================

        if (project.ManagerId == request.UserId)
        {
            return Result.Failure(new Error(
                "Project.CannotRemoveManager",
                "Không thể gỡ Quản lý dự án khỏi dự án. Vui lòng chuyển giao vai trò Quản lý dự án cho người khác trước.",
                ErrorType.Validation));
        }

        // ============================================================
        // 2. Find ProjectMember
        // ============================================================

        var member =
            await _projectRepository.GetMemberAsync(
                request.ProjectId,
                request.UserId,
                cancellationToken);

        if (member is null)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberNotFound);
        }

        // ============================================================
        // 3. Already removed
        // ============================================================

        if (!member.IsActive)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberAlreadyRemoved);
        }

        // ============================================================
        // 4. Soft remove
        // ============================================================

        var removeResult = member.Remove();

        if (removeResult.IsFailure)
        {
            return Result.Failure(
                removeResult.Error);
        }

        // ============================================================
        // 4.1. Hủy phân công toàn bộ các task đang giao cho thành viên trong dự án này
        // ============================================================
        var activeProjectAssignments = await _taskAssignmentRepository.GetActiveByProjectAndAssigneeAsync(
            request.ProjectId,
            request.UserId,
            cancellationToken);

        var unassignedTasks = new List<(Guid TaskId, Guid BoardId, string Title)>();
        foreach (var assignment in activeProjectAssignments)
        {
            var task = await _taskItemRepository.GetByIdAsync(assignment.TaskId, cancellationToken);
            assignment.Remove();
            if (task is not null && !task.IsDeleted)
            {
                unassignedTasks.Add((task.Id, task.BoardId, task.Title));
            }
        }

        // ============================================================
        // 4.2. Vô hiệu hóa mềm toàn bộ TaskWatcher của thành viên trong dự án này (giữ lịch sử, không xóa vật lý)
        // ============================================================
        if (_taskWatcherRepository is not null)
        {
            var activeWatchers = await _taskWatcherRepository.GetActiveByProjectAndUserAsync(
                request.ProjectId,
                request.UserId,
                cancellationToken);

            foreach (var watcher in activeWatchers)
            {
                watcher.Unwatch();
            }
        }

        // ============================================================
        // 5. Save
        // ============================================================
        await _audit.RecordAsync(
            AuditModule.ProjectManagement, AuditEntityType.ProjectMember, request.ProjectId, AuditAction.RemoveMember,
            $"Gỡ thành viên {request.UserId} khỏi dự án (hủy phân công {unassignedTasks.Count} công việc).",
            oldValues: new { request.UserId, UnassignedTaskCount = unassignedTasks.Count },
            cancellationToken: cancellationToken);
        await _activity.RecordAsync(
            ActivityType.ProjectMemberChanged, request.ProjectId,
            unassignedTasks.Count > 0
                ? $"Đã gỡ một thành viên khỏi dự án và hủy phân công {unassignedTasks.Count} công việc"
                : "Đã gỡ một thành viên khỏi dự án",
            cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        await _publisher.Publish(
            new ProjectMemberRemovedEvent(
                request.ProjectId,
                request.UserId,
                actorUserId,
                project.Name),
            cancellationToken);

        // Phát TaskUnassignedEvent cho từng task bị hủy phân công (gửi tới Reporter/PM, không bắn thừa cho người bị gỡ)
        foreach (var item in unassignedTasks.DistinctBy(x => x.TaskId))
        {
            await _publisher.Publish(
                new TaskUnassignedEvent(
                    item.TaskId,
                    request.ProjectId,
                    item.BoardId,
                    item.Title,
                    actorUserId,
                    new[] { request.UserId },
                    NotifyOwnersOnly: true,
                    RemovedMemberUserId: request.UserId),
                cancellationToken);
        }

        return Result.Success();
    }
}