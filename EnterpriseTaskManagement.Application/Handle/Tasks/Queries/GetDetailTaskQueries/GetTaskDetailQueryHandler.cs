using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;
using EnterpriseTaskManagement.Application.Handle.Tasks.Query.GetTaskDetail;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;

public sealed class GetTaskDetailQueryHandler
    : IRequestHandler<GetTaskDetailQuery, Result<TaskDetailResponse>>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUser _currentUser;

    public GetTaskDetailQueryHandler(
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        IUserRepository userRepository,
        ICurrentUser currentUser)
    {
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _userRepository = userRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<TaskDetailResponse>> Handle(
        GetTaskDetailQuery request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty)
        {
            return Result.Failure<TaskDetailResponse>(
                CommonErrors.Validation);
        }

        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure<TaskDetailResponse>(
                CommonErrors.NotFound);
        }

        var reporter = await _userRepository.GetByIdAsync(
            task.ReporterId,
            cancellationToken);

        var project = await _projectRepository.GetByIdAsync(
            task.ProjectId,
            cancellationToken);

        var canAccessProject = await _projectAccessService.CanAccessAsync(
            task.ProjectId,
            ProjectAction.View,
            cancellationToken);

        if (!canAccessProject)
        {
            return Result.Failure<TaskDetailResponse>(ProjectErrors.ProjectAccessDenied);
        }

        var currentUserId = _currentUser.UserId;
        var permissions = await TaskPermissionGuard.EvaluateAsync(
            task,
            _currentUser,
            _projectAccessService,
            cancellationToken);

        bool isAdmin = permissions.IsAdmin;
        bool isManager = permissions.IsProjectManager;
        bool isReporter = permissions.IsReporter;
        bool isViewerOnly = permissions.IsViewerOnly;
        bool canManageAssignees = permissions.CanManageAssignees;
        bool canManageSchedule = permissions.CanManageContentAndSchedule;
        bool canExecuteTask = permissions.CanExecuteTask;
        bool canMoveTask = permissions.CanMoveTask;
        bool canComment = permissions.CanComment;
        bool canApproveReview = permissions.CanApproveReview;
        bool canReopenTask = permissions.CanApproveReview && task.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Done;
        bool canDeleteTask = permissions.CanDeleteTask && task.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done;

        var activeAssignments = task.Assignees
            .Where(a => a.IsActive)
            .ToList();

        var activeAssigneeIds = activeAssignments
            .Select(a => a.EmployeeId)
            .Distinct()
            .ToList();

        var activeMembers = await _projectRepository.GetMembersByProjectIdAsync(
            task.ProjectId,
            cancellationToken) ?? new List<Domain.Entities.ProjectManagement.ProjectMember>();

        var activeParticipantIds = new HashSet<Guid>();
        if (project is not null && project.ManagerId != Guid.Empty)
            activeParticipantIds.Add(project.ManagerId);
        foreach (var m in activeMembers.Where(x => x.IsActive))
        {
            activeParticipantIds.Add(m.EmployeeId);
            if (m.User?.EmployeeProfile is not null)
            {
                activeParticipantIds.Add(m.User.EmployeeProfile.Id);
                activeParticipantIds.Add(m.User.EmployeeProfile.UserId);
            }
        }

        var actorCandidateIds = new HashSet<Guid>();
        if (currentUserId.HasValue && currentUserId.Value != Guid.Empty)
        {
            actorCandidateIds.Add(currentUserId.Value);
            foreach (var m in activeMembers.Where(x => x.IsActive && x.User?.EmployeeProfile is not null))
            {
                if (m.EmployeeId == currentUserId.Value || m.User!.EmployeeProfile!.UserId == currentUserId.Value)
                {
                    actorCandidateIds.Add(m.EmployeeId);
                    actorCandidateIds.Add(m.User.EmployeeProfile.Id);
                    if (m.User.EmployeeProfile.UserId != Guid.Empty)
                        actorCandidateIds.Add(m.User.EmployeeProfile.UserId);
                }
            }
        }

        var normalizedAssigneeIds = new List<Guid>(activeAssigneeIds.Count);
        var assigneeCards = new List<TaskAssigneeCard>(activeAssigneeIds.Count);
        foreach (var aid in activeAssigneeIds)
        {
            var matchedAssignment = activeAssignments.FirstOrDefault(a => a.EmployeeId == aid);
            var matchedActiveMember = activeMembers.FirstOrDefault(m =>
                m.EmployeeId == aid ||
                (m.User?.EmployeeProfile is not null &&
                 (m.User.EmployeeProfile.Id == aid || m.User.EmployeeProfile.UserId == aid)));

            var canonicalAssigneeId = matchedActiveMember?.EmployeeId ?? aid;
            if (!normalizedAssigneeIds.Contains(canonicalAssigneeId))
            {
                normalizedAssigneeIds.Add(canonicalAssigneeId);
            }

            string fullName = matchedActiveMember?.User?.EmployeeProfile?.FullName
                ?? matchedActiveMember?.User?.FullName
                ?? string.Empty;
            string username = matchedActiveMember?.User?.Username?.Value ?? string.Empty;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                var u = await _userRepository.GetByIdAsync(aid, cancellationToken);
                if (u is not null)
                {
                    fullName = u.EmployeeProfile?.FullName ?? u.FullName ?? string.Empty;
                    username = u.Username?.Value ?? string.Empty;
                }
            }

            var assignedBy = matchedAssignment?.AssignedBy ?? Guid.Empty;
            var canRemove = canManageAssignees && (
                isAdmin ||
                isManager ||
                actorCandidateIds.Contains(aid) ||
                actorCandidateIds.Contains(canonicalAssigneeId) ||
                (assignedBy != Guid.Empty && actorCandidateIds.Contains(assignedBy)));

            assigneeCards.Add(new TaskAssigneeCard
            {
                Id = canonicalAssigneeId,
                FullName = fullName,
                Username = username,
                IsFormerMember = !activeParticipantIds.Contains(aid) && !activeParticipantIds.Contains(canonicalAssigneeId),
                AssignedBy = assignedBy,
                CanRemove = canRemove
            });
        }

        var response = new TaskDetailResponse
        {
            Id = task.Id,

            ProjectId = task.ProjectId,
            ProjectName = project?.Name ?? string.Empty,
            ProjectCode = project?.Code ?? string.Empty,
            ProjectStatus = project?.Status.ToString() ?? string.Empty,
            ProjectStartDate = project?.StartDate,
            ProjectEndDate = project?.EndDate,
            CanAccessProject = canAccessProject,
            ProjectManagerId = project?.ManagerId,
            IsProjectManager = isManager,
            CanManageAssignees = canManageAssignees,
            CanManageSchedule = canManageSchedule,
            CanExecuteTask = canExecuteTask,
            CanMoveTask = canMoveTask,
            CanComment = canComment,
            CanApproveReview = canApproveReview,
            CanReopenTask = canReopenTask,
            CanDeleteTask = canDeleteTask,

            BoardId = task.BoardId,

            ColumnId = task.ColumnId,

            ParentTaskId = task.ParentTaskId,

            MilestoneId = task.MilestoneId,

            Title = task.Title,

            Description = task.Description,

            TaskType = task.TaskType,

            Priority = task.Priority,

            Status = task.Status,

            ReporterId = task.ReporterId,

            ReporterName = reporter?.FullName ?? string.Empty,

            Position = task.Position,

            Version = _taskItemRepository.GetCurrentVersion(task),

            Progress = task.Progress,

            StoryPoint = task.StoryPoint,

            EstimateHour = task.EstimateHour,

            StartDate = task.StartDate,

            DueDate = task.DueDate,

            CompletedDate = task.CompletedDate,
            IsOverdue = task.IsOverdue,
            DaysOverdue = task.DaysOverdue,
            IsCompletedLate = task.IsCompletedLate,
            DaysLate = task.DaysLate,

            IsArchived = task.IsArchived,

            CreatedAt = task.CreatedAt,
              // Người được giao task
            AssigneeIds = normalizedAssigneeIds,
            Assignees = assigneeCards,

            // Label của task
            LabelIds = task.TaskLabels
                .Where(l => l.IsActive)
                .Select(l => l.LabelId)
                .ToList()
        };
        return Result.Success(response);
    }
}