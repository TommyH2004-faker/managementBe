using System.Text.Json;
using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Features.NotificationChat.Queries.GetSystemNotificationsQuery;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.CreateAttachment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CompleteCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ReopenCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskCommentEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Application.Storages;
using EnterpriseTaskManagement.Domain.Entities.Communication;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Services;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Kiểm thử toàn bộ các hạng mục hoàn thiện Notification theo báo cáo Audit 25/11/2026:
/// - Bảo mật GET /api/notifications/system (chỉ Admin, non-Admin -> 403)
/// - Phân quyền người nhận theo Active Project Membership & hủy Watcher mềm khi gỡ thành viên
/// - NotificationSettingPolicy Phương án A (3 toggle chính xác)
/// - Chat Mention đi qua INotificationService với CHAT_MENTIONED
/// - TASK_CREATED chỉ gửi PM (không broadcast toàn bộ member), TASK_UPDATED bỏ qua Description
/// - Khôi phục có chọn lọc Checklist Complete/Reopen & Attachment Added
/// - Comment/Reply/Mention kiểm tra active membership & chống trùng
/// </summary>
public sealed class NotificationAuditRemediationTests
{
    private static string ResolveConnectionString()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EnterpriseTaskManagement.API", "appsettings.json")))
            dir = dir.Parent;

        var apiDir = Path.Combine(dir!.FullName, "EnterpriseTaskManagement.API");
        foreach (var fileName in new[] { "appsettings.Development.json", "appsettings.json" })
        {
            var path = Path.Combine(apiDir, fileName);
            if (!File.Exists(path)) continue;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var csElem) &&
                csElem.TryGetProperty("DefaultConnection", out var connElem))
            {
                var conn = connElem.GetString();
                if (!string.IsNullOrWhiteSpace(conn)) return conn;
            }
        }
        throw new InvalidOperationException("Không tìm thấy DefaultConnection.");
    }

    private static ApplicationDbContext CreateRealPostgresDb(ICurrentUser currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ResolveConnectionString())
            .Options;

        return new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            currentUser);
    }

    [Fact]
    public async Task SystemNotifications_NonAdminGets403_AdminAllowed()
    {
        var notifRepo = new Mock<INotificationRepository>();
        notifRepo.Setup(r => r.GetSystemPageAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SystemNotificationPage(Array.Empty<SystemNotificationDto>(), 0));

        var nonAdminUser = new Mock<ICurrentUser>();
        nonAdminUser.SetupGet(u => u.IsAdmin).Returns(false);

        var nonAdminHandler = new GetSystemNotificationsQueryHandler(notifRepo.Object, nonAdminUser.Object);
        var forbiddenResult = await nonAdminHandler.Handle(new GetSystemNotificationsQuery("general", 1, 20), CancellationToken.None);
        Assert.True(forbiddenResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, forbiddenResult.Error.Type);

        // Controller defense-in-depth check
        var ctrl = new NotificationsController(
            new Mock<IMediator>().Object,
            new Mock<IWebPushService>().Object,
            nonAdminUser.Object,
            null!,
            Options.Create(new WebPushOptions { Enabled = false }));
        var httpRes = Assert.IsType<ObjectResult>(await ctrl.GetSystemNotifications("general", 1, 20, CancellationToken.None));
        Assert.Equal(StatusCodes.Status403Forbidden, httpRes.StatusCode);

        // Admin allowed
        var adminUser = new Mock<ICurrentUser>();
        adminUser.SetupGet(u => u.IsAdmin).Returns(true);
        var adminHandler = new GetSystemNotificationsQueryHandler(notifRepo.Object, adminUser.Object);
        var okResult = await adminHandler.Handle(new GetSystemNotificationsQuery("general", 1, 20), CancellationToken.None);
        Assert.True(okResult.IsSuccess);
    }

    [Fact]
    public void NotificationSettingPolicy_OptionA_ExactMapping()
    {
        var userId = Guid.NewGuid();

        // 1. Tắt ProjectNotificationEnabled -> chỉ tắt PROJECT_STATUS_CHANGED & PROJECT_UPDATED
        var projectOff = NotificationSetting.Create(userId);
        projectOff.Update(email: false, push: false, sms: false, reminder: true, project: false, mention: true);

        Assert.False(NotificationSettingPolicy.IsInAppEnabled(projectOff, "PROJECT_STATUS_CHANGED", NotificationType.Project));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(projectOff, "PROJECT_UPDATED", NotificationType.Project));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(projectOff, "PROJECT_MEMBER_ADDED", NotificationType.Project));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(projectOff, "PROJECT_MEMBER_REMOVED", NotificationType.Project));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(projectOff, "PROJECT_DUE_SOON", NotificationType.Deadline));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(projectOff, "PROJECT_OVERDUE", NotificationType.Deadline));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(projectOff, "TASK_CHECKLIST_COMPLETED", NotificationType.Task));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(projectOff, "TASK_ATTACHMENT_ADDED", NotificationType.Task));

        // 2. Tắt TaskReminderEnabled -> tắt cả 4 loại Deadline (Task + Project)
        var reminderOff = NotificationSetting.Create(userId);
        reminderOff.Update(email: false, push: false, sms: false, reminder: false, project: true, mention: true);

        Assert.False(NotificationSettingPolicy.IsInAppEnabled(reminderOff, "TASK_DUE_SOON", NotificationType.Deadline));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(reminderOff, "TASK_OVERDUE", NotificationType.Deadline));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(reminderOff, "PROJECT_DUE_SOON", NotificationType.Deadline));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(reminderOff, "PROJECT_OVERDUE", NotificationType.Deadline));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(reminderOff, "PROJECT_UPDATED", NotificationType.Project));

        // 3. Tắt MentionNotificationEnabled -> tắt TASK_MENTIONED, TASK_REPLY_MENTIONED, CHAT_MENTIONED
        var mentionOff = NotificationSetting.Create(userId);
        mentionOff.Update(email: false, push: false, sms: false, reminder: true, project: true, mention: false);

        Assert.False(NotificationSettingPolicy.IsInAppEnabled(mentionOff, "TASK_MENTIONED", NotificationType.Mention));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(mentionOff, "TASK_REPLY_MENTIONED", NotificationType.Mention));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(mentionOff, "CHAT_MENTIONED", NotificationType.Mention));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(mentionOff, "TASK_COMMENTED", NotificationType.Comment));
    }

    [Fact]
    public async Task TaskNotificationRecipientResolver_LivePostgres_ExcludesRemovedMembersEvenIfWatcherOrReporter()
    {
        var currentUserMock = new Mock<ICurrentUser>();
        await using var db = CreateRealPostgresDb(currentUserMock.Object);

        var users = await db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && e.UserId != Guid.Empty)
            .OrderBy(e => e.Id)
            .Take(4)
            .ToListAsync();
        var deptId = await db.Departments.AsNoTracking().Where(d => d.IsActive).Select(d => d.Id).FirstAsync();
        Assert.True(users.Count >= 4);

        var pm = users[0];
        var activeMember = users[1];
        var removedWatcher = users[2];
        var actor = users[3];

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var project = Project.Create(
                $"NR{Guid.NewGuid():N}"[..12], "Recipient Scope Test", "",
                deptId, pm.UserId, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(10), ProjectPriority.Medium).Value!;
            project.Start(pm.UserId);
            db.Projects.Add(project);
            await db.SaveChangesAsync();

            var activePmMember = ProjectMember.Create(project.Id, activeMember.UserId).Value!;
            var removedPmMember = ProjectMember.Create(project.Id, removedWatcher.UserId).Value!;
            removedPmMember.Remove(); // Đã bị gỡ khỏi dự án!
            var actorMember = ProjectMember.Create(project.Id, actor.UserId).Value!;
            db.ProjectMembers.AddRange(activePmMember, removedPmMember, actorMember);

            var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
            db.KanbanBoards.Add(board);
            await db.SaveChangesAsync();

            var col = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
            db.KanbanColumns.Add(col);
            await db.SaveChangesAsync();

            // Task có Reporter là removedWatcher và Watcher cũng là removedWatcher!
            var task = TaskItem.Create(
                project.Id, board.Id, col.Id, "Test Task", "",
                TaskType.Task, TaskPriority.Medium, removedWatcher.UserId, null, null).Value!;
            task.AddAssignee(activeMember.Id, pm.UserId);
            db.TaskItems.Add(task);
            await db.SaveChangesAsync();

            db.TaskWatchers.Add(TaskWatcher.Create(task.Id, removedWatcher.UserId, pm.UserId).Value!);
            await db.SaveChangesAsync();

            var resolver = new TaskNotificationRecipientResolver(db);
            var recipients = await resolver.ResolveAsync(task.Id, actor.UserId);

            Assert.Contains(pm.UserId, recipients);
            Assert.Contains(activeMember.UserId, recipients);
            Assert.DoesNotContain(removedWatcher.UserId, recipients); // Đã bị gỡ khỏi dự án -> KHÔNG được nhận
            Assert.DoesNotContain(actor.UserId, recipients);          // Actor -> KHÔNG tự nhận
        }
        finally
        {
            await tx.RollbackAsync();
        }
    }

    [Fact]
    public async Task RemoveProjectMember_SoftDeactivatesTaskWatchers_WhilePreservingHistory()
    {
        var managerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var project = Project.Create("PRW1", "Proj Watcher", "", Guid.NewGuid(), managerId, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(10), ProjectPriority.Medium).Value!;
        project.Start(managerId);
        var member = ProjectMember.Create(project.Id, memberId).Value!;
        var watcher = TaskWatcher.Create(Guid.NewGuid(), memberId, managerId).Value!;
        Assert.True(watcher.IsActive);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        projectRepo.Setup(r => r.GetMemberAsync(project.Id, memberId, It.IsAny<CancellationToken>())).ReturnsAsync(member);

        var assignRepo = new Mock<ITaskAssignmentRepository>();
        assignRepo.Setup(r => r.GetActiveByProjectAndAssigneeAsync(project.Id, memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskAssignment>());

        var watcherRepo = new Mock<ITaskWatcherRepository>();
        watcherRepo.Setup(r => r.GetActiveByProjectAndUserAsync(project.Id, memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskWatcher> { watcher });

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(managerId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo.Object,
            assignRepo.Object,
            new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            new Mock<IPublisher>().Object,
            watcherRepo.Object);

        var res = await handler.Handle(new RemoveProjectMemberCommand(project.Id, memberId), CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.False(watcher.IsActive); // Vô hiệu hóa mềm (Unwatch), không xóa vật lý
        watcherRepo.Verify(w => w.DeleteAsync(It.IsAny<TaskWatcher>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TaskCreated_NotifiesOnlyProjectManager_NotBroadcast_AndSkipsWhenCreatorIsPmOrPmIsAssigned()
    {
        var pmId = Guid.NewGuid();
        var memberCreatorId = Guid.NewGuid();
        var otherMemberId = Guid.NewGuid();
        var project = Project.Create("PTC1", "Proj TC", "", Guid.NewGuid(), pmId, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(5), ProjectPriority.Medium).Value!;

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var empRepo = new Mock<IEmployeeProfileRepository>();
        var notifService = new Mock<INotificationService>();
        var handler = new TaskChangeNotificationHandler(
            notifService.Object,
            new Mock<IProjectNotificationRecipientResolver>().Object,
            new Mock<ITaskNotificationRecipientResolver>().Object,
            empRepo.Object,
            new Mock<ILogger<TaskChangeNotificationHandler>>().Object,
            projectRepo.Object);

        // 1. Member tạo task chưa giao cho PM -> chỉ gửi PM
        await handler.Handle(
            new TaskCreatedEvent(Guid.NewGuid(), project.Id, Guid.NewGuid(), "New Task", memberCreatorId, new[] { otherMemberId }),
            CancellationToken.None);

        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), NotificationType.Task, NotificationPriority.Normal,
            memberCreatorId,
            It.Is<IEnumerable<Guid>>(ids => ids.Count() == 1 && ids.Contains(pmId)),
            It.IsAny<Guid?>(), null, null, project.Id, It.IsAny<Guid?>(), "TASK_CREATED", null, true, It.IsAny<CancellationToken>()), Times.Once);

        notifService.Invocations.Clear();

        // 2. PM tự tạo task -> không gửi TASK_CREATED
        await handler.Handle(
            new TaskCreatedEvent(Guid.NewGuid(), project.Id, Guid.NewGuid(), "PM Task", pmId, Array.Empty<Guid>()),
            CancellationToken.None);
        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(),
            It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<Guid?>(), It.IsAny<Guid?>(), "TASK_CREATED", It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);

        // 3. Member tạo task và giao thẳng cho PM -> không gửi trùng TASK_CREATED vì PM đã nhận TASK_ASSIGNED
        await handler.Handle(
            new TaskCreatedEvent(Guid.NewGuid(), project.Id, Guid.NewGuid(), "Task For PM", memberCreatorId, new[] { pmId }),
            CancellationToken.None);
        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(),
            It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<Guid?>(), It.IsAny<Guid?>(), "TASK_CREATED", It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateTask_DescriptionOrStartDateOrSameDayDueTime_DoesNotPublish_WhileRealDueDateAndNullTransitionsPublish()
    {
        var managerId = Guid.NewGuid();
        var project = Project.Create("PTU1", "Proj TU", "", Guid.NewGuid(), managerId, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start(managerId);
        var baseStart = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var baseDueMorning = new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);
        var task = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Same Title", "Old Desc", TaskType.Task, TaskPriority.Medium, managerId, baseStart, baseDueMorning).Value!;

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.CanWriteAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(EnterpriseTaskManagement.Domain.Common.Results.Result.Success());
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(managerId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);
        var publisher = new Mock<IPublisher>();
        var activityTrail = new Mock<IActivityTrail>();

        var scheduleValidator = new Mock<ITaskScheduleValidator>();
        scheduleValidator.Setup(v => v.ValidateTaskScheduleAsync(
                It.IsAny<Project>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<bool>(),
                It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(EnterpriseTaskManagement.Domain.Common.Results.Result.Success<IReadOnlyList<string>>(Array.Empty<string>()));

        var handler = new UpdateTaskCommandHandler(
            taskRepo.Object, projectRepo.Object, access.Object, scheduleValidator.Object,
            new Mock<IAuditTrail>().Object, activityTrail.Object,
            new Mock<IUnitOfWork>().Object, currentUser.Object, publisher.Object);

        // 1. Chỉ đổi Description -> KHÔNG phát TASK_UPDATED, nhưng vẫn ghi ActivityLog
        var resDesc = await handler.Handle(
            new UpdateTaskCommand(task.Id, "Same Title", "Updated Description Only", TaskPriority.Medium, baseStart, baseDueMorning),
            CancellationToken.None);
        Assert.True(resDesc.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskUpdatedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        activityTrail.Verify(a => a.RecordAsync(
            EnterpriseTaskManagement.Domain.Enums.AuditEnum.ActivityType.TaskUpdated, task.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);

        // 2. Chỉ đổi StartDate -> KHÔNG phát TASK_UPDATED, vẫn ghi ActivityLog
        var newStart = baseStart.AddDays(2);
        var resStart = await handler.Handle(
            new UpdateTaskCommand(task.Id, "Same Title", "Updated Description Only", TaskPriority.Medium, newStart, baseDueMorning),
            CancellationToken.None);
        Assert.True(resStart.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskUpdatedEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        // 3. DueDate chỉ đổi giờ trong cùng ngày (08:00 -> 22:30 UTC cùng ngày 2026-12-10) -> KHÔNG phát TASK_UPDATED
        var sameDayEvening = new DateTime(2026, 12, 10, 22, 30, 0, DateTimeKind.Utc);
        var resSameDay = await handler.Handle(
            new UpdateTaskCommand(task.Id, "Same Title", "Updated Description Only", TaskPriority.Medium, newStart, sameDayEvening),
            CancellationToken.None);
        Assert.True(resSameDay.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskUpdatedEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        // 4. DueDate đổi sang ngày khác -> CÓ phát TASK_UPDATED (chỉ chứa trường "hạn chót")
        var nextWeekDue = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
        var resDueChanged = await handler.Handle(
            new UpdateTaskCommand(task.Id, "Same Title", "Updated Description Only", TaskPriority.Medium, newStart, nextWeekDue),
            CancellationToken.None);
        Assert.True(resDueChanged.IsSuccess);
        publisher.Verify(p => p.Publish(
            It.Is<TaskUpdatedEvent>(e => e.ChangedFields.Count == 1 && e.ChangedFields.Contains("hạn chót")),
            It.IsAny<CancellationToken>()), Times.Once);

        // 5. DueDate từ có ngày -> null -> CÓ phát TASK_UPDATED
        publisher.Invocations.Clear();
        var resDueCleared = await handler.Handle(
            new UpdateTaskCommand(task.Id, "Same Title", "Updated Description Only", TaskPriority.Medium, newStart, null),
            CancellationToken.None);
        Assert.True(resDueCleared.IsSuccess);
        publisher.Verify(p => p.Publish(
            It.Is<TaskUpdatedEvent>(e => e.ChangedFields.Contains("hạn chót")),
            It.IsAny<CancellationToken>()), Times.Once);

        // 6. DueDate từ null -> có ngày -> CÓ phát TASK_UPDATED
        publisher.Invocations.Clear();
        var resDueSetFromNull = await handler.Handle(
            new UpdateTaskCommand(task.Id, "Same Title", "Updated Description Only", TaskPriority.Medium, newStart, nextWeekDue),
            CancellationToken.None);
        Assert.True(resDueSetFromNull.IsSuccess);
        publisher.Verify(p => p.Publish(
            It.Is<TaskUpdatedEvent>(e => e.ChangedFields.Contains("hạn chót")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChecklistCompleteReopen_AndAttachmentAdded_PublishSelectiveNotificationsOnlyOnRealChange()
    {
        var actorId = Guid.NewGuid();
        var task = TaskItem.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Task CA", "", TaskType.Task, TaskPriority.Medium, actorId, null, null).Value!;
        var checklist = Checklist.Create(task.Id, "CL 1").Value!;
        var item = ChecklistItem.Create(checklist.Id, "Viết unit test", 0).Value!;

        var itemRepo = new Mock<IChecklistItemRepository>();
        itemRepo.Setup(r => r.GetByIdAsync(item.Id, It.IsAny<CancellationToken>())).ReturnsAsync(item);
        itemRepo.Setup(r => r.GetByChecklistIdAsync(checklist.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { item });
        var clRepo = new Mock<IChecklistRepository>();
        clRepo.Setup(r => r.GetByIdAsync(checklist.Id, It.IsAny<CancellationToken>())).ReturnsAsync(checklist);
        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(actorId);
        var publisher = new Mock<IPublisher>();

        // 1. Complete checklist item (false -> true) -> phát 1 lần
        var completeHandler = new CompleteChecklistItemHandler(
            itemRepo.Object, clRepo.Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object,
            taskRepo.Object, currentUser.Object, publisher.Object);
        Assert.True((await completeHandler.Handle(new CompleteChecklistItemCommand(item.Id), CancellationToken.None)).IsSuccess);
        publisher.Verify(p => p.Publish(
            It.Is<TaskChecklistItemToggledEvent>(e => e.TaskId == task.Id && e.IsCompleted && e.NotificationCode == "TASK_CHECKLIST_COMPLETED"),
            It.IsAny<CancellationToken>()), Times.Once);

        // 2. Complete lại lần nữa khi đã hoàn thành -> không phát trùng
        publisher.Invocations.Clear();
        await completeHandler.Handle(new CompleteChecklistItemCommand(item.Id), CancellationToken.None);
        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        // 3. Reopen checklist item (true -> false) -> phát TASK_CHECKLIST_REOPENED
        var reopenHandler = new ReopenChecklistItemHandler(
            itemRepo.Object, clRepo.Object, new Mock<IUnitOfWork>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            taskRepo.Object, currentUser.Object, publisher.Object);
        Assert.True((await reopenHandler.Handle(new ReopenChecklistItemCommand(item.Id), CancellationToken.None)).IsSuccess);
        publisher.Verify(p => p.Publish(
            It.Is<TaskChecklistItemToggledEvent>(e => e.TaskId == task.Id && !e.IsCompleted && e.NotificationCode == "TASK_CHECKLIST_REOPENED"),
            It.IsAny<CancellationToken>()), Times.Once);

        // 4. Attachment Added: thành công -> phát TASK_ATTACHMENT_ADDED; thất bại (định dạng cấm) -> không phát
        publisher.Invocations.Clear();
        var attRepo = new Mock<ITaskAttachmentRepository>();
        attRepo.Setup(r => r.GetTotalStorageByProjectIdAsync(task.ProjectId, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        var storage = new Mock<IFileStorageService>();
        storage.Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FileStorageResult("stored.pdf", "https://files/stored.pdf"));

        var attHandler = new CreateAttachmentHandler(
            attRepo.Object, new Mock<IActivityTrail>().Object, storage.Object, new Mock<IUnitOfWork>().Object,
            taskRepo.Object, publisher.Object);

        var failAtt = await attHandler.Handle(
            new CreateAttachmentCommand(task.Id, "virus.exe", "virus.exe", "application/octet-stream", 10, new MemoryStream(new byte[] { 1 }), actorId),
            CancellationToken.None);
        Assert.True(failAtt.IsFailure);
        publisher.Verify(p => p.Publish(It.IsAny<TaskAttachmentAddedEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        var okAtt = await attHandler.Handle(
            new CreateAttachmentCommand(task.Id, "spec.pdf", "spec.pdf", "application/pdf", 1024, new MemoryStream(new byte[] { 1, 2 }), actorId),
            CancellationToken.None);
        Assert.True(okAtt.IsSuccess);
        publisher.Verify(p => p.Publish(
            It.Is<TaskAttachmentAddedEvent>(e => e.TaskId == task.Id && e.FileName == "spec.pdf" && e.NotificationCode == "TASK_ATTACHMENT_ADDED"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TaskCommentAdded_ExcludesOutsiderFromMention_AndDeduplicatesMentionFromCommented()
    {
        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var mentionedMemberId = Guid.NewGuid();
        var outsiderId = Guid.NewGuid();
        var otherWatcherId = Guid.NewGuid();
        var task = TaskItem.Create(projectId, boardId, Guid.NewGuid(), "Comment Task", "", TaskType.Task, TaskPriority.Medium, otherWatcherId, null, null).Value!;

        var notifService = new Mock<INotificationService>();
        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var taskRecipients = new Mock<ITaskNotificationRecipientResolver>();
        taskRecipients.Setup(r => r.ResolveAsync(task.Id, authorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { mentionedMemberId, otherWatcherId });

        var projectRecipients = new Mock<IProjectNotificationRecipientResolver>();
        projectRecipients.Setup(r => r.ResolveActiveMembersAsync(projectId, Guid.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { authorId, mentionedMemberId, otherWatcherId }); // outsiderId KHÔNG có trong dự án

        var handler = new TaskCommentAddedEventHandler(
            notifService.Object,
            taskRepo.Object,
            new Mock<ITaskAssignmentRepository>().Object,
            new Mock<IEmployeeProfileRepository>().Object,
            taskRecipients.Object,
            new Mock<ILogger<TaskCommentAddedEventHandler>>().Object,
            projectRecipients.Object);

        await handler.Handle(
            new TaskCommentAddedEvent(task.Id, Guid.NewGuid(), authorId, "Check @member @outsider", new[] { mentionedMemberId, outsiderId, authorId }, null, projectId, boardId),
            CancellationToken.None);

        // Chỉ mentionedMemberId nhận TASK_MENTIONED (loại trừ outsiderId và authorId)
        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), NotificationType.Mention, NotificationPriority.High,
            authorId,
            It.Is<IEnumerable<Guid>>(ids => ids.Count() == 1 && ids.Contains(mentionedMemberId)),
            task.Id, null, null, projectId, boardId, "TASK_MENTIONED", null, true, It.IsAny<CancellationToken>()), Times.Once);

        // Chỉ otherWatcherId nhận TASK_COMMENTED (loại trừ mentionedMemberId để không trùng)
        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), NotificationType.Comment, NotificationPriority.Normal,
            authorId,
            It.Is<IEnumerable<Guid>>(ids => ids.Count() == 1 && ids.Contains(otherWatcherId)),
            task.Id, null, null, projectId, boardId, "TASK_COMMENTED", null, true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChatSendMessage_RoutesMentionThroughNotificationServiceWithChatMentionedCode()
    {
        var senderId = Guid.NewGuid();
        var mentionedId = Guid.NewGuid();
        var conv = Conversation.CreateGroup("Nhóm dự án", senderId, new[] { senderId, mentionedId }).Value!;

        var chatRepo = new Mock<IChatRepository>();
        chatRepo.Setup(r => r.GetConversationAsync(conv.Id, true, It.IsAny<CancellationToken>())).ReturnsAsync(conv);
        chatRepo.Setup(r => r.IsActiveMemberAsync(conv.Id, senderId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        chatRepo.Setup(r => r.GetActiveMemberIdsAsync(conv.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Guid> { senderId, mentionedId });
        chatRepo.Setup(r => r.GetUserNamesAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string> { [senderId] = "An", [mentionedId] = "Bình" });

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(senderId);

        var notifService = new Mock<INotificationService>();
        var handler = new SendMessageCommandHandler(
            chatRepo.Object,
            currentUser.Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<IChatNotifier>().Object,
            notifService.Object,
            new Mock<ILogger<SendMessageCommandHandler>>().Object);

        var res = await handler.Handle(
            new SendMessageCommand(conv.Id, "Chào @Bình", null, null, new[] { mentionedId, mentionedId, senderId }, Array.Empty<Guid>()),
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        notifService.Verify(s => s.SendToUsersAsync(
            "An đã nhắc đến bạn",
            "Chào @Bình",
            NotificationType.Mention,
            NotificationPriority.Normal,
            senderId,
            It.Is<IEnumerable<Guid>>(ids => ids.Count() == 1 && ids.Contains(mentionedId)),
            null,
            conv.Id,
            It.IsAny<Guid?>(),
            null,
            null,
            "CHAT_MENTIONED",
            null,
            true,
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
