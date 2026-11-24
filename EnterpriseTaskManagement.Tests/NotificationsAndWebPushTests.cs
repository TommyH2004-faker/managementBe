using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using MediatR;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskMoveEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Services;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class NotificationsAndWebPushTests
{
    private static ApplicationDbContext CreateInMemoryDb()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_test_{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    [Fact]
    public void NotificationSettingPolicy_RespectsFlags_AndAlwaysSendsCriticalCodes()
    {
        var setting = NotificationSetting.Create(Guid.NewGuid());
        setting.Update(email: false, push: false, sms: false, reminder: false, project: false, mention: false);

        // Nhóm quan trọng luôn gửi in-app bất kể tắt cài đặt
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(setting, "TASK_ASSIGNED", NotificationType.Assignment));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(setting, "TASK_UNASSIGNED", NotificationType.Assignment));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(setting, "TASK_APPROVED", NotificationType.Task));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(setting, "TASK_REJECTED", NotificationType.Task));
        Assert.True(NotificationSettingPolicy.IsInAppEnabled(setting, "TASK_IMPORTED", NotificationType.Assignment));

        // Nhóm có cờ tắt -> bị lọc
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(setting, "PROJECT_UPDATED", NotificationType.Project));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(setting, "TASK_OVERDUE", NotificationType.Deadline));
        Assert.False(NotificationSettingPolicy.IsInAppEnabled(setting, "TASK_MENTIONED", NotificationType.Mention));
    }

    [Fact]
    public async Task TaskMovedEventHandler_SkipsWhenMovingToDone_ToPreventDuplicateWithTaskCompleted()
    {
        var notifService = new Mock<INotificationService>();
        var handler = new TaskMovedEventHandler(
            notifService.Object,
            new Mock<ITaskItemRepository>().Object,
            new Mock<ITaskNotificationRecipientResolver>().Object,
            new Mock<ILogger<TaskMovedEventHandler>>().Object);

        await handler.Handle(
            new TaskMovedEvent(Guid.NewGuid(), "T1", TaskStatusEnum.Review, TaskStatusEnum.Done, "Done", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(),
            It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task BulkImportedEvent_SendsExactlyOneNotificationPerAssignee_AndOneToPm()
    {
        var actorId = Guid.NewGuid();
        var pmId = Guid.NewGuid();
        var dev1 = Guid.NewGuid();
        var dev2 = Guid.NewGuid();

        var notifService = new Mock<INotificationService>();
        var handler = new TaskChangeNotificationHandler(
            notifService.Object,
            new Mock<IProjectNotificationRecipientResolver>().Object,
            new Mock<ITaskNotificationRecipientResolver>().Object,
            new Mock<ITaskAssignmentRepository>().Object,
            new Mock<IEmployeeProfileRepository>().Object,
            new Mock<ILogger<TaskChangeNotificationHandler>>().Object);

        await handler.Handle(
            new TasksBulkImportedEvent(
                Guid.NewGuid(), Guid.NewGuid(), "Proj Alpha", actorId, pmId, 5,
                new Dictionary<Guid, int> { [dev1] = 3, [dev2] = 2 }),
            CancellationToken.None);

        // dev1 nhận 1 thông báo (3 task), dev2 nhận 1 thông báo (2 task), pmId nhận 1 thông báo tổng hợp
        notifService.Verify(s => s.SendToEmployeesAsync(
            It.IsAny<string>(), It.Is<string>(c => c.Contains("3 công việc")),
            NotificationType.Assignment, NotificationPriority.High, actorId,
            It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { dev1 })),
            null, null, null, It.IsAny<Guid?>(), It.IsAny<Guid?>(), "TASK_IMPORTED", It.IsAny<string?>(), true,
            It.IsAny<CancellationToken>()), Times.Once);

        notifService.Verify(s => s.SendToEmployeesAsync(
            It.IsAny<string>(), It.Is<string>(c => c.Contains("2 công việc")),
            NotificationType.Assignment, NotificationPriority.High, actorId,
            It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { dev2 })),
            null, null, null, It.IsAny<Guid?>(), It.IsAny<Guid?>(), "TASK_IMPORTED", It.IsAny<string?>(), true,
            It.IsAny<CancellationToken>()), Times.Once);

        notifService.Verify(s => s.SendToEmployeesAsync(
            It.IsAny<string>(), It.Is<string>(c => c.Contains("5 công việc")),
            NotificationType.Task, NotificationPriority.Normal, actorId,
            It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { pmId })),
            null, null, null, It.IsAny<Guid?>(), It.IsAny<Guid?>(), "TASK_IMPORTED", It.IsAny<string?>(), true,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void NotificationTimeFormatter_FormatsVietnamTimezone_WithoutUtcSuffix()
    {
        var utc = new DateTime(2026, 11, 24, 10, 30, 0, DateTimeKind.Utc);
        var formatted = NotificationTimeFormatter.FormatDateTime(utc, "Asia/Ho_Chi_Minh");

        Assert.Equal("24/11/2026 17:30", formatted);
        Assert.DoesNotContain("UTC", formatted);
    }

    [Fact]
    public async Task WebPushService_Upsert_Deliver_DeactivateOn410_AndNeverThrowOnError()
    {
        await using var db = CreateInMemoryDb();
        var userId = Guid.NewGuid();
        var options = Options.Create(new WebPushOptions
        {
            PublicKey = "TEST_PUBLIC_KEY",
            PrivateKey = "TEST_PRIVATE_KEY",
            Subject = "mailto:test@local",
            MaxFailureCount = 2
        });

        var transport = new Mock<IWebPushTransport>();
        var service = new WebPushService(db, transport.Object, options, new Mock<ILogger<WebPushService>>().Object);

        // 1. Upsert cùng endpoint 2 lần -> chỉ có 1 bản ghi, keys được cập nhật
        await service.SaveSubscriptionAsync(userId, "https://push.example/ep1", "key1", "auth1", "Chrome");
        await service.SaveSubscriptionAsync(userId, "https://push.example/ep1", "key2", "auth2", "Edge");

        Assert.Equal(1, await db.PushSubscriptions.CountAsync());
        var sub = await db.PushSubscriptions.SingleAsync();
        Assert.Equal("key2", sub.P256dh);
        Assert.True(sub.IsActive);

        // 2. Gửi thành công -> cập nhật LastUsedAt
        transport.Setup(t => t.SendAsync("https://push.example/ep1", "key2", "auth2", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebPushSendOutcome.Delivered);

        var ok = await service.SendPushPayloadAsync(userId, new WebPushPayload("Tiêu đề", "Nội dung", "/notifications", "tag-1", Guid.NewGuid()));
        Assert.True(ok);
        sub = await db.PushSubscriptions.SingleAsync();
        Assert.NotNull(sub.LastUsedAt);
        Assert.Equal(0, sub.FailureCount);

        // 3. HTTP 410 Gone -> tự động đặt IsActive = false
        transport.Setup(t => t.SendAsync("https://push.example/ep1", "key2", "auth2", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebPushSendOutcome.GoneOrNotFound);

        var gone = await service.SendPushPayloadAsync(userId, new WebPushPayload("T2", "B2", "/notifications", "tag-2", Guid.NewGuid()));
        Assert.False(gone);
        sub = await db.PushSubscriptions.SingleAsync();
        Assert.False(sub.IsActive);
    }

    [Fact]
    public async Task NotificationService_PushException_DoesNotFailNotificationPersistence_AndExcludesSender()
    {
        await using var db = CreateInMemoryDb();
        var senderId = Guid.NewGuid();
        var recipientId = Guid.NewGuid();

        var notifRepo = new Mock<INotificationRepository>();
        notifRepo.Setup(r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .Callback<Notification, CancellationToken>((n, _) => db.Notifications.Add(n))
            .Returns(Task.CompletedTask);

        var notifier = new Mock<INotificationNotifier>();
        var webPush = new Mock<IWebPushService>();
        webPush.Setup(w => w.ShouldSendPush("TASK_ASSIGNED")).Returns(true);
        webPush.Setup(w => w.SendPushPayloadAsync(recipientId, It.IsAny<WebPushPayload>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Simulated push server outage"));

        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(() => db.SaveChangesAsync());

        var service = new NotificationService(
            db, notifRepo.Object, notifier.Object, webPush.Object, uow.Object,
            new Mock<ILogger<NotificationService>>().Object);

        // Gửi tới [senderId, recipientId] -> senderId bị loại trừ, lỗi push không ném ngoại lệ
        await service.SendToUsersAsync(
            "Phân công", "Bạn được giao task X", NotificationType.Assignment, NotificationPriority.High,
            senderId, new[] { senderId, recipientId },
            taskId: Guid.NewGuid(), projectId: Guid.NewGuid(), notificationCode: "TASK_ASSIGNED");

        var saved = await db.Notifications.Include(n => n.Recipients).SingleAsync();
        Assert.Single(saved.Recipients);
        Assert.Equal(recipientId, saved.Recipients.First().UserId);
        notifier.Verify(n => n.NotificationReceivedAsync(recipientId, It.IsAny<Application.DTOs.NotificationItem>(), It.IsAny<CancellationToken>()), Times.Once);
        notifier.Verify(n => n.NotificationReceivedAsync(senderId, It.IsAny<Application.DTOs.NotificationItem>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
