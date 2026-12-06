using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.RemindCalendarTask;

public sealed record CalendarTaskRemindResultDto(
    Guid TaskId,
    string TaskTitle,
    int RecipientCount,
    int? DaysRemaining,
    string DeadlineSummary,
    string TargetScope,
    DateTime SentAtUtc
);

public sealed record RemindCalendarTaskCommand(
    Guid TaskId,
    string TargetScope = "project",
    string? CustomMessage = null
) : IRequest<Result<CalendarTaskRemindResultDto>>;

public sealed class RemindCalendarTaskCommandHandler
    : IRequestHandler<RemindCalendarTaskCommand, Result<CalendarTaskRemindResultDto>>
{
    private readonly ITaskItemRepository _taskRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly IProjectNotificationRecipientResolver _projectRecipients;
    private readonly ITaskNotificationRecipientResolver _taskRecipients;
    private readonly ICalendarRepository _calendarRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly INotificationService _notificationService;
    private readonly IActivityTrail _activityTrail;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RemindCalendarTaskCommandHandler(
        ITaskItemRepository taskRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        IProjectNotificationRecipientResolver projectRecipients,
        ITaskNotificationRecipientResolver taskRecipients,
        ICalendarRepository calendarRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        INotificationService notificationService,
        IActivityTrail activityTrail,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _taskRepository = taskRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _projectRecipients = projectRecipients;
        _taskRecipients = taskRecipients;
        _calendarRepository = calendarRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _notificationService = notificationService;
        _activityTrail = activityTrail;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<Result<CalendarTaskRemindResultDto>> Handle(
        RemindCalendarTaskCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = _currentUser.UserId;
        if (!actorUserId.HasValue || actorUserId.Value == Guid.Empty)
            return Result.Failure<CalendarTaskRemindResultDto>(CommonErrors.Unauthorized);

        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted || task.IsArchived)
        {
            return Result.Failure<CalendarTaskRemindResultDto>(
                new Error("Calendar.TaskNotFound", "Không tìm thấy công việc cần nhắc nhở.", ErrorType.NotFound));
        }

        var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted || project.Status == ProjectStatus.Cancelled)
        {
            return Result.Failure<CalendarTaskRemindResultDto>(
                new Error("Calendar.ProjectInactive", "Dự án đã hủy hoặc không còn hoạt động.", ErrorType.Validation));
        }

        // QUY TẮC PHÂN QUYỀN CHẶT CHẼ:
        // Chỉ Quản trị viên (Admin), Quản lý dự án (PM / Role ProjectManager), hoặc Trưởng phòng chủ quản mới được gửi nhắc việc.
        var actorCandidateIds = await _calendarRepository.ResolveUserAndEmployeeIdsAsync(
            actorUserId.Value,
            cancellationToken);

        var isProjectManager = (project.ManagerId != Guid.Empty &&
            actorCandidateIds.Contains(project.ManagerId)) ||
            await _projectAccessService.IsProjectManagerAsync(project.Id, actorUserId.Value, cancellationToken);

        if (!_currentUser.IsAdmin && !isProjectManager)
        {
            return Result.Failure<CalendarTaskRemindResultDto>(
                new Error(
                    "Calendar.ForbiddenRemindRole",
                    "Chỉ Quản trị viên (Admin) hoặc Quản lý dự án (PM) mới có quyền gửi thông báo nhắc việc.",
                    ErrorType.Forbidden));
        }

        var canAccess = await _projectAccessService.CanAccessAsync(
            task.ProjectId,
            ProjectAction.View,
            cancellationToken);

        if (!canAccess && !_currentUser.IsAdmin && !isProjectManager)
        {
            return Result.Failure<CalendarTaskRemindResultDto>(
                new Error("Calendar.ForbiddenRemind", "Bạn không có quyền truy cập dự án này.", ErrorType.Forbidden));
        }

        if (task.Status == DomainTaskStatus.Done)
        {
            return Result.Failure<CalendarTaskRemindResultDto>(
                new Error("Calendar.TaskAlreadyDone", "Công việc đã hoàn thành nên không cần gửi thông báo nhắc việc.", ErrorType.Validation));
        }

        var normalizedTarget = (request.TargetScope ?? "project").Trim().ToLowerInvariant();
        if (normalizedTarget is not ("project" or "task" or "assignees"))
        {
            normalizedTarget = "project";
        }

        var recipientUserIds = new HashSet<Guid>();

        if (normalizedTarget == "project")
        {
            var projectMembers = await _projectRecipients.ResolveActiveMembersAsync(
                project.Id,
                actorUserId.Value,
                cancellationToken);
            foreach (var uid in projectMembers)
            {
                if (uid != Guid.Empty && uid != actorUserId.Value)
                    recipientUserIds.Add(uid);
            }
        }
        else if (normalizedTarget == "task")
        {
            var taskRelated = await _taskRecipients.ResolveAsync(
                task.Id,
                actorUserId.Value,
                cancellationToken);
            foreach (var uid in taskRelated)
            {
                if (uid != Guid.Empty && uid != actorUserId.Value)
                    recipientUserIds.Add(uid);
            }
        }
        else
        {
            var activeAssigneeRawIds = task.Assignees
                .Where(a => a.IsActive && a.EmployeeId != Guid.Empty)
                .Select(a => a.EmployeeId)
                .Distinct()
                .ToList();

            var projectMemberPool = (await _projectRecipients.ResolveActiveMembersAsync(
                project.Id,
                actorUserId.Value,
                cancellationToken)).ToHashSet();

            foreach (var rawId in activeAssigneeRawIds)
            {
                var candidates = await _calendarRepository.ResolveUserAndEmployeeIdsAsync(rawId, cancellationToken);
                foreach (var cid in candidates)
                {
                    if (projectMemberPool.Contains(cid) && cid != actorUserId.Value)
                        recipientUserIds.Add(cid);
                }
            }
        }

        if (recipientUserIds.Count == 0)
        {
            return Result.Failure<CalendarTaskRemindResultDto>(
                new Error(
                    "Calendar.NoRecipients",
                    "Không có thành viên nào khác (ngoài bạn) trong phạm vi đã chọn để nhận thông báo nhắc việc.",
                    ErrorType.Validation));
        }

        var senderProfile = await _employeeProfileRepository.GetByUserIdAsync(actorUserId.Value, cancellationToken)
            ?? await _employeeProfileRepository.GetByIdAsync(actorUserId.Value, cancellationToken);
        var rolePrefix = _currentUser.IsAdmin ? "Quản trị viên" : "Quản lý dự án";
        var senderDisplay = !string.IsNullOrWhiteSpace(senderProfile?.FullName)
            ? $"{rolePrefix} {senderProfile.FullName}"
            : rolePrefix;

        var statusLabelVi = task.Status switch
        {
            DomainTaskStatus.InProgress => "Đang thực hiện",
            DomainTaskStatus.Review => "Chờ duyệt",
            _ => "Cần làm"
        };

        // Tính chính xác số ngày còn lại đến hạn theo phần ngày chuẩn UTC
        var todayUtc = DateTime.UtcNow.Date;
        int? daysRemaining = null;
        string titleCountdownTag;
        string deadlineSummary;

        if (task.DueDate.HasValue)
        {
            var diff = (task.DueDate.Value.Date - todayUtc).Days;
            daysRemaining = diff;

            if (diff > 0)
            {
                titleCountdownTag = $"Còn {diff} ngày đến hạn";
                deadlineSummary = $"còn {diff} ngày đến hạn hoàn thành ({task.DueDate.Value:dd/MM/yyyy})";
            }
            else if (diff == 0)
            {
                titleCountdownTag = "Hạn hoàn thành hôm nay";
                deadlineSummary = $"hôm nay là hạn hoàn thành ({task.DueDate.Value:dd/MM/yyyy} — còn 0 ngày)";
            }
            else
            {
                var overdueDays = Math.Abs(diff);
                titleCountdownTag = $"Quá hạn {overdueDays} ngày";
                deadlineSummary = $"đã quá hạn {overdueDays} ngày (Hạn chót: {task.DueDate.Value:dd/MM/yyyy})";
            }
        }
        else
        {
            titleCountdownTag = "Chưa đặt hạn";
            deadlineSummary = "chưa được thiết lập hạn hoàn thành";
        }

        var cleanNote = (request.CustomMessage ?? string.Empty).Trim();
        if (cleanNote.Length > 300)
        {
            cleanNote = cleanNote[..300];
        }

        var notificationTitle = $"Nhắc việc cần làm • {titleCountdownTag}";
        var notificationContent = string.IsNullOrWhiteSpace(cleanNote)
            ? $"{senderDisplay} nhắc thực hiện công việc '{task.Title}' ({statusLabelVi}) thuộc dự án '{project.Name}': {deadlineSummary}."
            : $"{senderDisplay} nhắc thực hiện công việc '{task.Title}' ({statusLabelVi}) thuộc dự án '{project.Name}' ({deadlineSummary}). Ghi chú: \"{cleanNote}\"";

        await _notificationService.SendToUsersAsync(
            title: notificationTitle,
            content: notificationContent,
            type: NotificationType.Task,
            priority: NotificationPriority.High,
            senderUserId: actorUserId.Value,
            recipientUserIds: recipientUserIds,
            taskId: task.Id,
            projectId: project.Id,
            boardId: task.BoardId,
            notificationCode: "TASK_REMINDER",
            deduplicationKey: null,
            excludeSender: true,
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            ActivityType.Task,
            task.Id,
            $"{senderDisplay} đã gửi nhắc việc ({titleCountdownTag}) tới {recipientUserIds.Count} thành viên.",
            string.IsNullOrWhiteSpace(cleanNote) ? null : cleanNote,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new CalendarTaskRemindResultDto(
            TaskId: task.Id,
            TaskTitle: task.Title,
            RecipientCount: recipientUserIds.Count,
            DaysRemaining: daysRemaining,
            DeadlineSummary: deadlineSummary,
            TargetScope: normalizedTarget,
            SentAtUtc: DateTime.UtcNow));
    }
}
