using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskAssignEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;

public sealed class RemoveProjectMemberCommandHandler
    : IRequestHandler<RemoveProjectMemberCommand, Result<RemoveProjectMemberResultDto>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskAssignmentRepository _taskAssignmentRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ITaskWatcherRepository? _taskWatcherRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly IDepartmentRepository? _departmentRepository;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IProjectAccessService? _projectAccessService;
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
        ITaskWatcherRepository? taskWatcherRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        IDepartmentRepository? departmentRepository = null,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IProjectAccessService? projectAccessService = null)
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
        _employeeProfileRepository = employeeProfileRepository;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result<RemoveProjectMemberResultDto>> Handle(
        RemoveProjectMemberCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 0. Check Authentication
        // ============================================================
        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
        {
            return Result.Failure<RemoveProjectMemberResultDto>(CommonErrors.Unauthorized);
        }

        // ============================================================
        // 1. Check Project & Authorization (Admin hoặc PM dự án)
        // ============================================================
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null || project.IsDeleted)
            return Result.Failure<RemoveProjectMemberResultDto>(ProjectErrors.ProjectNotFound);

        bool isManager = project.ManagerId == actorUserId ||
            (_projectAccessService is not null &&
             await _projectAccessService.IsProjectManagerAsync(project.Id, actorUserId, cancellationToken));
        bool isAdmin = _currentUser.IsAdmin;

        if (!isManager && !isAdmin)
        {
            return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                "ProjectMember.RemoveForbidden",
                "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền gỡ thành viên khỏi dự án.",
                ErrorType.Forbidden));
        }

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ManageMembers, isAdminOrManager: true);
        if (guardResult.IsFailure)
            return Result.Failure<RemoveProjectMemberResultDto>(guardResult.Error);

        // ============================================================
        // 1.1. Không cho phép xóa PM dự án
        // ============================================================
        if (project.ManagerId == request.UserId)
        {
            return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                "Project.CannotRemoveManager",
                "Không thể gỡ Quản lý dự án khỏi dự án. Vui lòng chuyển giao vai trò Quản lý dự án cho người khác trước.",
                ErrorType.Validation));
        }

        // ============================================================
        // 2. Find ProjectMember & Resolve Candidate IDs (UserId + EmployeeProfileId)
        // ============================================================
        var member = await _projectRepository.GetMemberAsync(
            request.ProjectId,
            request.UserId,
            cancellationToken);

        if (member is null)
        {
            return Result.Failure<RemoveProjectMemberResultDto>(ProjectErrors.ProjectMemberNotFound);
        }

        if (!member.IsActive)
        {
            return Result.Failure<RemoveProjectMemberResultDto>(ProjectErrors.ProjectMemberAlreadyRemoved);
        }

        var candidateMemberIds = new HashSet<Guid> { request.UserId };
        string? removedMemberName = member.User?.EmployeeProfile?.FullName ?? member.User?.FullName;
        Guid canonicalRemovedUserId = member.User?.EmployeeProfile?.UserId is { } uid && uid != Guid.Empty
            ? uid
            : member.EmployeeId != Guid.Empty
                ? member.EmployeeId
                : request.UserId;

        if (member.EmployeeId != Guid.Empty)
            candidateMemberIds.Add(member.EmployeeId);

        if (member.User?.EmployeeProfile is not null)
        {
            candidateMemberIds.Add(member.User.EmployeeProfile.Id);
            candidateMemberIds.Add(member.User.EmployeeProfile.UserId);
        }

        if (_employeeProfileRepository is not null)
        {
            var byUser = await _employeeProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
            if (byUser is not null)
            {
                candidateMemberIds.Add(byUser.Id);
                candidateMemberIds.Add(byUser.UserId);
                removedMemberName ??= byUser.FullName;
                if (byUser.UserId != Guid.Empty)
                    canonicalRemovedUserId = byUser.UserId;
            }
        }
        candidateMemberIds.Remove(Guid.Empty);

        // Kiểm tra lại PM theo cả cặp ID
        if (candidateMemberIds.Contains(project.ManagerId))
        {
            return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                "Project.CannotRemoveManager",
                "Không thể gỡ Quản lý dự án khỏi dự án. Vui lòng chuyển giao vai trò Quản lý dự án cho người khác trước.",
                ErrorType.Validation));
        }

        // ============================================================
        // 2.1. Không cho phép xóa Trưởng phòng chủ quản khỏi dự án của phòng ban
        // ============================================================
        if (_departmentRepository is not null && project.DepartmentId != Guid.Empty)
        {
            var dept = await _departmentRepository.GetByIdAsync(project.DepartmentId, cancellationToken);
            if (dept is not null)
            {
                var (deptHeadUserId, _) = await DepartmentManagerSyncHelper.GetExistingDepartmentManagerAsync(
                    dept,
                    _departmentMemberRepository,
                    _employeeProfileRepository,
                    cancellationToken);

                var deptHeadIds = new HashSet<Guid>();
                if (dept.ManagerUserId.HasValue && dept.ManagerUserId.Value != Guid.Empty)
                    deptHeadIds.Add(dept.ManagerUserId.Value);

                if (deptHeadUserId.HasValue && deptHeadUserId.Value != Guid.Empty)
                {
                    deptHeadIds.Add(deptHeadUserId.Value);
                    if (_employeeProfileRepository is not null)
                    {
                        var headProfile = await _employeeProfileRepository.GetByUserIdAsync(deptHeadUserId.Value, cancellationToken);
                        if (headProfile is not null)
                        {
                            deptHeadIds.Add(headProfile.Id);
                            deptHeadIds.Add(headProfile.UserId);
                        }
                    }
                }

                if (candidateMemberIds.Overlaps(deptHeadIds))
                {
                    return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                        "Project.CannotRemoveDepartmentManager",
                        "Không thể gỡ Trưởng phòng chủ quản khỏi dự án của phòng ban (thành viên bắt buộc).",
                        ErrorType.Validation));
                }
            }
        }

        // ============================================================
        // 3. Phân loại các công việc đang giao cho thành viên trong dự án
        //    - Task CHƯA hoàn thành (Status != Done): bắt buộc chọn Reassign hoặc Unassign
        //    - Task ĐÃ hoàn thành (Status == Done): giữ nguyên người thực hiện để lưu lịch sử & báo cáo
        // ============================================================
        var activeProjectAssignments = new List<TaskAssignment>();
        var seenAssignmentIds = new HashSet<Guid>();
        foreach (var candidateId in candidateMemberIds)
        {
            var matched = await _taskAssignmentRepository.GetActiveByProjectAndAssigneeAsync(
                request.ProjectId,
                candidateId,
                cancellationToken);
            if (matched is null) continue;
            foreach (var item in matched)
            {
                if (seenAssignmentIds.Add(item.Id))
                {
                    activeProjectAssignments.Add(item);
                }
            }
        }

        var incompletePairs = new List<(TaskAssignment Assignment, TaskItem Task)>();
        int preservedCompletedTaskCount = 0;
        var countedCompletedTaskIds = new HashSet<Guid>();

        foreach (var assignment in activeProjectAssignments)
        {
            var task = await _taskItemRepository.GetByIdAsync(assignment.TaskId, cancellationToken);
            if (task is null || task.IsDeleted)
                continue;

            if (task.Status == DomainTaskStatus.Done)
            {
                // Task ĐÃ hoàn thành -> giữ nguyên 100% TaskAssignment (không gọi assignment.Remove())
                if (countedCompletedTaskIds.Add(task.Id))
                    preservedCompletedTaskCount++;
            }
            else
            {
                incompletePairs.Add((assignment, task));
            }
        }

        var distinctIncompleteTasks = incompletePairs
            .Select(x => x.Task)
            .DistinctBy(t => t.Id)
            .ToList();

        var normalizedAction = request.TaskAction?.Trim();
        bool isReassign = string.Equals(normalizedAction, "Reassign", StringComparison.OrdinalIgnoreCase);
        bool isUnassign = string.Equals(normalizedAction, "Unassign", StringComparison.OrdinalIgnoreCase);

        if (distinctIncompleteTasks.Count > 0 && !isReassign && !isUnassign)
        {
            return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                "ProjectMember.IncompleteTasksResolutionRequired",
                $"Nhân viên này còn {distinctIncompleteTasks.Count} công việc chưa hoàn thành trong dự án. Vui lòng chọn phương án Chuyển giao (Reassign) hoặc Bỏ gán (Unassign).",
                ErrorType.Conflict));
        }

        var allActiveProjectMembers = await _projectRepository.GetMembersByProjectIdAsync(
            request.ProjectId,
            cancellationToken) ?? new List<Domain.Entities.ProjectManagement.ProjectMember>();

        Guid? targetAssigneeUserId = null;
        string? targetAssigneeName = null;
        var targetAssigneeCandidateIds = new HashSet<Guid>();

        if (distinctIncompleteTasks.Count > 0 && isReassign)
        {
            if (!request.ReassignToUserId.HasValue || request.ReassignToUserId.Value == Guid.Empty)
            {
                return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                    "ProjectMember.ReassignTargetRequired",
                    "Vui lòng chọn thành viên nhận chuyển giao công việc.",
                    ErrorType.Validation));
            }

            var requestedTargetId = request.ReassignToUserId.Value;
            if (candidateMemberIds.Contains(requestedTargetId))
            {
                return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                    "ProjectMember.InvalidReassignTarget",
                    "Không thể chuyển giao công việc cho chính thành viên đang bị xóa.",
                    ErrorType.Validation));
            }

            var matchedActiveMember = allActiveProjectMembers.FirstOrDefault(m =>
                m.IsActive &&
                !candidateMemberIds.Contains(m.EmployeeId) &&
                (m.EmployeeId == requestedTargetId ||
                 (m.User?.EmployeeProfile is not null &&
                  (m.User.EmployeeProfile.Id == requestedTargetId || m.User.EmployeeProfile.UserId == requestedTargetId))));

            bool isTargetProjectManager = requestedTargetId == project.ManagerId;
            if (matchedActiveMember is null && !isTargetProjectManager)
            {
                return Result.Failure<RemoveProjectMemberResultDto>(new Error(
                    "ProjectMember.InvalidReassignTarget",
                    "Người nhận chuyển giao phải là thành viên đang hoạt động của dự án.",
                    ErrorType.Validation));
            }

            targetAssigneeUserId = matchedActiveMember?.User?.EmployeeProfile?.UserId is { } tUid && tUid != Guid.Empty
                ? tUid
                : matchedActiveMember?.EmployeeId ?? requestedTargetId;
            targetAssigneeName = matchedActiveMember?.User?.EmployeeProfile?.FullName
                ?? matchedActiveMember?.User?.FullName;

            targetAssigneeCandidateIds.Add(requestedTargetId);
            targetAssigneeCandidateIds.Add(targetAssigneeUserId.Value);
            if (matchedActiveMember?.User?.EmployeeProfile is not null)
            {
                targetAssigneeCandidateIds.Add(matchedActiveMember.User.EmployeeProfile.Id);
                targetAssigneeCandidateIds.Add(matchedActiveMember.User.EmployeeProfile.UserId);
            }
            if (_employeeProfileRepository is not null)
            {
                var targetProf = await _employeeProfileRepository.GetByUserIdAsync(targetAssigneeUserId.Value, cancellationToken);
                if (targetProf is not null)
                {
                    targetAssigneeCandidateIds.Add(targetProf.Id);
                    targetAssigneeCandidateIds.Add(targetProf.UserId);
                    targetAssigneeName ??= targetProf.FullName;
                }
            }
            targetAssigneeCandidateIds.Remove(Guid.Empty);
        }

        // ============================================================
        // 4. Thực thi TOÀN BỘ trong MỘT DB Transaction nguyên tử
        // ============================================================
        var nowUtc = DateTime.UtcNow;
        var reassignedTasks = new List<(Guid TaskId, Guid BoardId, string Title)>();
        var unassignedTasks = new List<(Guid TaskId, Guid BoardId, string Title)>();

        await _unitOfWork.BeginTransactionScopeAsync(cancellationToken);
        try
        {
            var removeResult = member.Remove(actorUserId, nowUtc);
            if (removeResult.IsFailure)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result.Failure<RemoveProjectMemberResultDto>(removeResult.Error);
            }

            // Gỡ đồng bộ nếu có bản ghi ProjectMember trùng theo EmployeeProfile.Id
            foreach (var extraMember in allActiveProjectMembers.Where(m =>
                         m.IsActive &&
                         m.Id != member.Id &&
                         (candidateMemberIds.Contains(m.EmployeeId) ||
                          (m.User?.EmployeeProfile is not null && candidateMemberIds.Contains(m.User.EmployeeProfile.Id)))))
            {
                extraMember.Remove(actorUserId, nowUtc);
            }

            // Xử lý các công việc CHƯA hoàn thành
            foreach (var (assignment, _) in incompletePairs)
            {
                assignment.Remove();
            }

            if (distinctIncompleteTasks.Count > 0)
            {
                if (isReassign && targetAssigneeUserId.HasValue)
                {
                    foreach (var task in distinctIncompleteTasks)
                    {
                        var taskAssignments = await _taskAssignmentRepository.GetByTaskIdAsync(task.Id, cancellationToken)
                            ?? Array.Empty<TaskAssignment>();

                        var existingTargetAssignment = taskAssignments.FirstOrDefault(a =>
                            targetAssigneeCandidateIds.Contains(a.EmployeeId));

                        if (existingTargetAssignment is not null)
                        {
                            if (!existingTargetAssignment.IsActive)
                                existingTargetAssignment.Restore();
                        }
                        else
                        {
                            var createdAssign = TaskAssignment.Create(task.Id, targetAssigneeUserId.Value, actorUserId);
                            if (createdAssign.IsSuccess && createdAssign.Value is not null)
                            {
                                await _taskAssignmentRepository.AddAsync(createdAssign.Value, cancellationToken);
                            }
                        }

                        reassignedTasks.Add((task.Id, task.BoardId, task.Title));
                    }
                }
                else
                {
                    foreach (var task in distinctIncompleteTasks)
                    {
                        unassignedTasks.Add((task.Id, task.BoardId, task.Title));
                    }
                }
            }

            // Vô hiệu hóa mềm TaskWatcher của thành viên trong dự án
            if (_taskWatcherRepository is not null)
            {
                foreach (var candidateId in candidateMemberIds)
                {
                    var activeWatchers = await _taskWatcherRepository.GetActiveByProjectAndUserAsync(
                        request.ProjectId,
                        candidateId,
                        cancellationToken);
                    if (activeWatchers is null) continue;

                    foreach (var watcher in activeWatchers.Where(w => w.IsActive))
                    {
                        watcher.Unwatch();
                    }
                }
            }

            var affectedTitles = (isReassign ? reassignedTasks : unassignedTasks)
                .Select(t => t.Title)
                .ToArray();

            var actionSummary = distinctIncompleteTasks.Count == 0
                ? $"Gỡ thành viên '{removedMemberName ?? canonicalRemovedUserId.ToString()}' khỏi dự án (giữ lịch sử {preservedCompletedTaskCount} công việc đã hoàn thành)."
                : isReassign
                    ? $"Gỡ thành viên '{removedMemberName ?? canonicalRemovedUserId.ToString()}' khỏi dự án và chuyển giao {reassignedTasks.Count} công việc chưa xong cho '{targetAssigneeName ?? targetAssigneeUserId.ToString()}'."
                    : $"Gỡ thành viên '{removedMemberName ?? canonicalRemovedUserId.ToString()}' khỏi dự án và bỏ gán {unassignedTasks.Count} công việc chưa xong.";

            await _audit.RecordAsync(
                AuditModule.ProjectManagement,
                AuditEntityType.ProjectMember,
                request.ProjectId,
                AuditAction.RemoveMember,
                actionSummary,
                oldValues: new
                {
                    RemovedUserId = canonicalRemovedUserId,
                    RemovedMemberName = removedMemberName,
                    IncompleteTaskCount = distinctIncompleteTasks.Count,
                    PreservedCompletedTaskCount = preservedCompletedTaskCount
                },
                newValues: new
                {
                    IsActive = false,
                    RemovedAt = nowUtc,
                    RemovedByUserId = actorUserId,
                    TaskAction = distinctIncompleteTasks.Count > 0 ? (isReassign ? "Reassign" : "Unassign") : "None",
                    ReassignToUserId = targetAssigneeUserId,
                    AffectedTasks = affectedTitles
                },
                cancellationToken: cancellationToken);

            await _activity.RecordAsync(
                ActivityType.ProjectMemberChanged,
                request.ProjectId,
                actionSummary,
                affectedTitles.Length > 0 ? $"Công việc bị ảnh hưởng: {string.Join(", ", affectedTitles)}" : null,
                cancellationToken: cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        // ============================================================
        // 5. Gửi Thông báo sau khi Transaction Commit thành công
        // ============================================================
        var resolvedTaskAction = distinctIncompleteTasks.Count > 0
            ? (isReassign ? "Reassign" : "Unassign")
            : null;
        var affectedTaskTitleList = (isReassign ? reassignedTasks : unassignedTasks)
            .Select(x => x.Title)
            .ToList();

        await _publisher.Publish(
            new ProjectMemberRemovedEvent(
                request.ProjectId,
                canonicalRemovedUserId,
                actorUserId,
                project.Name,
                ProjectManagerUserId: project.ManagerId != Guid.Empty ? project.ManagerId : null,
                RemovedMemberName: removedMemberName,
                TaskAction: resolvedTaskAction,
                ReassignedToUserId: targetAssigneeUserId,
                ReassignedToName: targetAssigneeName,
                AffectedTaskTitles: affectedTaskTitleList),
            cancellationToken);

        if (isReassign && targetAssigneeUserId.HasValue)
        {
            foreach (var item in reassignedTasks.DistinctBy(x => x.TaskId))
            {
                await _publisher.Publish(
                    new TaskAssignedEvent(
                        item.TaskId,
                        item.Title,
                        actorUserId,
                        new[] { targetAssigneeUserId.Value },
                        request.ProjectId,
                        item.BoardId),
                    cancellationToken);
            }
        }
        else if (unassignedTasks.Count > 0)
        {
            foreach (var item in unassignedTasks.DistinctBy(x => x.TaskId))
            {
                await _publisher.Publish(
                    new TaskUnassignedEvent(
                        item.TaskId,
                        request.ProjectId,
                        item.BoardId,
                        item.Title,
                        actorUserId,
                        new[] { canonicalRemovedUserId },
                        NotifyOwnersOnly: true,
                        RemovedMemberUserId: canonicalRemovedUserId),
                    cancellationToken);
            }
        }

        return Result.Success(new RemoveProjectMemberResultDto(
            request.ProjectId,
            canonicalRemovedUserId,
            reassignedTasks.Count,
            unassignedTasks.Count,
            preservedCompletedTaskCount));
    }
}
