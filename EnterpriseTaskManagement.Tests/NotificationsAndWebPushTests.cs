using EnterpriseTaskManagement.API.Controllers;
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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
    public async Task TaskCompletedEvent_OnlySendsTaskApproved_AndSkipsNonApprovedBranch()
    {
        var taskId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var recipientId = Guid.NewGuid();

        var notifService = new Mock<INotificationService>();
        var resolver = new Mock<ITaskNotificationRecipientResolver>();
        resolver.Setup(r => r.ResolveActiveAssigneesAsync(taskId, actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { recipientId });

        var handler = new TaskAssignmentNotificationHandler(
            notifService.Object,
            resolver.Object,
            new Mock<ITaskItemRepository>().Object,
            new Mock<IProjectRepository>().Object,
            new Mock<ILogger<TaskAssignmentNotificationHandler>>().Object);

        // S9: IsApproved = false -> không còn gửi TASK_COMPLETED
        await handler.Handle(
            new TaskCompletedEvent(taskId, projectId, boardId, "Task X", actorId, IsApproved: false),
            CancellationToken.None);

        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(),
            It.IsAny<Guid>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Never);

        // IsApproved = true -> gửi đúng 1 TASK_APPROVED (không dùng BuildUserActionKey)
        await handler.Handle(
            new TaskCompletedEvent(taskId, projectId, boardId, "Task X", actorId, IsApproved: true),
            CancellationToken.None);

        notifService.Verify(s => s.SendToUsersAsync(
            It.IsAny<string>(), It.IsAny<string>(), NotificationType.Task, NotificationPriority.Normal,
            actorId, It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { recipientId })),
            taskId, null, null, projectId, boardId, "TASK_APPROVED", null, true,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BulkImportedEvent_SendsSingleSummaryNotificationToPm_WhenActorIsNotPm()
    {
        var actorId = Guid.NewGuid();
        var pmId = Guid.NewGuid();

        var notifService = new Mock<INotificationService>();
        var handler = new TaskChangeNotificationHandler(
            notifService.Object,
            new Mock<IProjectNotificationRecipientResolver>().Object,
            new Mock<ITaskNotificationRecipientResolver>().Object,
            new Mock<IEmployeeProfileRepository>().Object,
            new Mock<ILogger<TaskChangeNotificationHandler>>().Object);

        // S13: Import 7 cột chỉ gửi 1 thông báo tổng hợp TASK_IMPORTED cho PM (khi actor != PM)
        await handler.Handle(
            new TasksBulkImportedEvent(Guid.NewGuid(), Guid.NewGuid(), "Proj Alpha", actorId, pmId, 5),
            CancellationToken.None);

        notifService.Verify(s => s.SendToEmployeesAsync(
            It.IsAny<string>(), It.Is<string>(c => c.Contains("5 công việc")),
            NotificationType.Task, NotificationPriority.Normal, actorId,
            It.Is<IEnumerable<Guid>>(ids => ids.SequenceEqual(new[] { pmId })),
            null, null, null, It.IsAny<Guid?>(), It.IsAny<Guid?>(), "TASK_IMPORTED", null, true,
            It.IsAny<CancellationToken>()), Times.Once);

        // Nếu PM tự import -> không gửi thừa
        notifService.Invocations.Clear();
        await handler.Handle(
            new TasksBulkImportedEvent(Guid.NewGuid(), Guid.NewGuid(), "Proj Alpha", pmId, pmId, 3),
            CancellationToken.None);

        notifService.Verify(s => s.SendToEmployeesAsync(
            It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<NotificationType>(), It.IsAny<NotificationPriority>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Never);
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
    public async Task WebPush_WhenDisabledByConfig_DoesNotCallPushService_AndPushEndpointsReturn404()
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
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(() => db.SaveChangesAsync());

        // S12: WebPushOptions mặc định Enabled = false
        var service = new NotificationService(
            db, notifRepo.Object, notifier.Object, webPush.Object, uow.Object,
            new Mock<ILogger<NotificationService>>().Object,
            Options.Create(new WebPushOptions { Enabled = false }));

        await service.SendToUsersAsync(
            "Phân công", "Bạn được giao task X", NotificationType.Assignment, NotificationPriority.High,
            senderId, new[] { senderId, recipientId },
            taskId: Guid.NewGuid(), projectId: Guid.NewGuid(), notificationCode: "TASK_ASSIGNED");

        // In-App + SignalR vẫn hoạt động bình thường, loại trừ sender; KHÔNG gọi IWebPushService
        var saved = await db.Notifications.Include(n => n.Recipients).SingleAsync();
        Assert.Single(saved.Recipients);
        Assert.Equal(recipientId, saved.Recipients.First().UserId);
        notifier.Verify(n => n.NotificationReceivedAsync(recipientId, It.IsAny<Application.DTOs.NotificationItem>(), It.IsAny<CancellationToken>()), Times.Once);
        webPush.Verify(w => w.ShouldSendPush(It.IsAny<string?>()), Times.Never);
        webPush.Verify(w => w.SendPushPayloadAsync(It.IsAny<Guid>(), It.IsAny<WebPushPayload>(), It.IsAny<CancellationToken>()), Times.Never);

        // /api/push/* trả 404 NotFound khi WebPush:Enabled = false
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(recipientId);
        var pushController = new PushController(webPush.Object, currentUser.Object, Options.Create(new WebPushOptions { Enabled = false }));

        Assert.IsType<NotFoundObjectResult>(pushController.GetPublicKey());
        Assert.IsType<NotFoundObjectResult>(await pushController.GetStatus(CancellationToken.None));
        Assert.IsType<NotFoundObjectResult>(await pushController.Subscribe(new PushSubscribeRequest("https://ep", "p", "a"), CancellationToken.None));
        Assert.IsType<NotFoundObjectResult>(await pushController.Unsubscribe(new PushUnsubscribeRequest("https://ep"), CancellationToken.None));

        // Legacy /api/notifications/push/* cũng trả 404 và GET/PUT /api/notifications/settings bỏ trường push
        var notifController = new NotificationsController(
            new Mock<IMediator>().Object,
            webPush.Object,
            currentUser.Object,
            db,
            Options.Create(new WebPushOptions { Enabled = false }));

        Assert.IsType<NotFoundObjectResult>(notifController.GetVapidPublicKey());
        Assert.IsType<NotFoundObjectResult>(await notifController.SubscribePush(new PushSubscriptionApiRequest("https://ep", "p", "a"), CancellationToken.None));
        Assert.IsType<NotFoundObjectResult>(await notifController.SendTestPush(new PushTestApiRequest("T", "M"), CancellationToken.None));

        var getSettingsRes = Assert.IsType<OkObjectResult>(await notifController.GetSettings(CancellationToken.None));
        var getJson = System.Text.Json.JsonSerializer.Serialize(getSettingsRes.Value);
        Assert.DoesNotContain("pushNotificationEnabled", getJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("taskReminderEnabled", getJson, StringComparison.OrdinalIgnoreCase);

        var putSettingsRes = Assert.IsType<OkObjectResult>(await notifController.UpdateSettings(
            new UpdateNotificationSettingsRequest(true, false, true, PushNotificationEnabled: true),
            CancellationToken.None));
        var putJson = System.Text.Json.JsonSerializer.Serialize(putSettingsRes.Value);
        Assert.DoesNotContain("pushNotificationEnabled", putJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("projectNotificationEnabled", putJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(Skip = "S12: Web Push đã tắt mặc định (WebPush:Enabled=false), giữ lại để dùng khi bật lại")]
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

    [Fact(Skip = "S12: Web Push đã tắt mặc định (WebPush:Enabled=false), giữ lại để dùng khi bật lại")]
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

    [Fact(Skip = "S12: Web Push đã tắt mặc định (WebPush:Enabled=false), giữ lại để dùng khi bật lại")]
    public async Task WebPushLifecycle_UserALogout_StopsReceivingPush_WhilePreservingSetting()
    {
        await using var db = CreateInMemoryDb();
        var userA = Guid.NewGuid();
        const string sharedEndpoint = "https://fcm.googleapis.com/fcm/send/shared-browser-ep-1";

        var options = Options.Create(new WebPushOptions
        {
            PublicKey = "TEST_PUBLIC_KEY",
            PrivateKey = "TEST_PRIVATE_KEY",
            Subject = "mailto:test@local"
        });
        var transport = new Mock<IWebPushTransport>();
        transport.Setup(t => t.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebPushSendOutcome.Delivered);

        var service = new WebPushService(db, transport.Object, options, new Mock<ILogger<WebPushService>>().Object);

        // 1. User A đăng ký Web Push
        await service.SaveSubscriptionAsync(userA, sharedEndpoint, "p256dh-a", "auth-a", "Chrome");
        Assert.True(await service.SendPushPayloadAsync(userA, new WebPushPayload("T1", "B1", "/notifications", "t1", Guid.NewGuid())));

        // 2. User A đăng xuất (preserveSetting: true -> không tắt PushNotificationEnabled trong cài đặt)
        var deactivated = await service.UnsubscribeAsync(userA, sharedEndpoint, preserveSetting: true);
        Assert.Equal(1, deactivated);

        // 3. A không còn nhận push sau khi logout
        transport.Invocations.Clear();
        var deliveredAfterLogout = await service.SendPushPayloadAsync(userA, new WebPushPayload("T2", "B2", "/notifications", "t2", Guid.NewGuid()));
        Assert.False(deliveredAfterLogout);
        transport.Verify(t => t.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

        // 4. Cài đặt PushNotificationEnabled của A vẫn giữ true để tự đăng ký lại khi login lần sau
        var settingA = await db.NotificationSettings.SingleAsync(x => x.UserId == userA);
        Assert.True(settingA.PushNotificationEnabled);
    }

    [Fact(Skip = "S12: Web Push đã tắt mặc định (WebPush:Enabled=false), giữ lại để dùng khi bật lại")]
    public async Task WebPushLifecycle_UserBLogsInSameBrowser_OnlyUserBReceivesPush_AndSingleRecordOwnedByB()
    {
        await using var db = CreateInMemoryDb();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        const string sharedEndpoint = "https://fcm.googleapis.com/fcm/send/shared-browser-ep-2";

        var options = Options.Create(new WebPushOptions
        {
            PublicKey = "TEST_PUBLIC_KEY",
            PrivateKey = "TEST_PRIVATE_KEY",
            Subject = "mailto:test@local"
        });
        var transport = new Mock<IWebPushTransport>();
        transport.Setup(t => t.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WebPushSendOutcome.Delivered);

        var service = new WebPushService(db, transport.Object, options, new Mock<ILogger<WebPushService>>().Object);

        // 1. User A đăng ký rồi đăng xuất
        await service.SaveSubscriptionAsync(userA, sharedEndpoint, "p256dh-1", "auth-1", "Chrome");
        await service.UnsubscribeAsync(userA, sharedEndpoint, preserveSetting: true);

        // 2. User B đăng nhập trên cùng trình duyệt -> gọi subscribe với cùng Endpoint
        await service.SaveSubscriptionAsync(userB, sharedEndpoint, "p256dh-1", "auth-1", "Chrome");

        // Chỉ còn 1 bản ghi duy nhất và thuộc về User B
        var allSubs = await db.PushSubscriptions.ToListAsync();
        Assert.Single(allSubs);
        Assert.Equal(userB, allSubs[0].UserId);
        Assert.True(allSubs[0].IsActive);

        // 3. Gửi push cho A -> không gửi; gửi push cho B -> chỉ B nhận
        var sentToA = await service.SendPushPayloadAsync(userA, new WebPushPayload("For A", "Body A", "/notifications", "a", Guid.NewGuid()));
        Assert.False(sentToA);

        var sentToB = await service.SendPushPayloadAsync(userB, new WebPushPayload("For B", "Body B", "/notifications", "b", Guid.NewGuid()));
        Assert.True(sentToB);
        transport.Verify(t => t.SendAsync(sharedEndpoint, "p256dh-1", "auth-1", It.Is<string>(j => j.Contains("For B")),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(Skip = "S12: Web Push đã tắt mặc định (WebPush:Enabled=false), giữ lại để dùng khi bật lại")]
    public async Task WebPushLifecycle_TwoUsersSubscribeSameEndpointWithoutLogout_TransfersOwnershipToLatestUser()
    {
        await using var db = CreateInMemoryDb();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        const string sharedEndpoint = "https://fcm.googleapis.com/fcm/send/shared-browser-ep-3";

        var service = new WebPushService(
            db,
            new Mock<IWebPushTransport>().Object,
            Options.Create(new WebPushOptions { PublicKey = "PUB", PrivateKey = "PRIV", Subject = "mailto:t@l" }),
            new Mock<ILogger<WebPushService>>().Object);

        await service.SaveSubscriptionAsync(userA, sharedEndpoint, "key-a", "auth-a", "Chrome");
        await service.SaveSubscriptionAsync(userB, sharedEndpoint, "key-b", "auth-b", "Chrome");

        var subs = await db.PushSubscriptions.ToListAsync();
        Assert.Single(subs);
        Assert.Equal(userB, subs[0].UserId);
        Assert.Equal("key-b", subs[0].P256dh);
        Assert.True(subs[0].IsActive);
        Assert.Equal(0, await service.CountActiveSubscriptionsAsync(userA));
        Assert.Equal(1, await service.CountActiveSubscriptionsAsync(userB));
    }

    [Fact(Skip = "S12: Web Push đã tắt mặc định (WebPush:Enabled=false), giữ lại để dùng khi bật lại")]
    public async Task WebPushLifecycle_UnsubscribeAnotherUsersEndpoint_IsRejectedWith403Forbidden()
    {
        await using var db = CreateInMemoryDb();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        const string endpointOfB = "https://fcm.googleapis.com/fcm/send/ep-owned-by-b";

        var service = new WebPushService(
            db,
            new Mock<IWebPushTransport>().Object,
            Options.Create(new WebPushOptions { PublicKey = "PUB", PrivateKey = "PRIV", Subject = "mailto:t@l" }),
            new Mock<ILogger<WebPushService>>().Object);

        await service.SaveSubscriptionAsync(userB, endpointOfB, "key-b", "auth-b", "Edge");

        // 1. Tầng Service từ chối bằng UnauthorizedAccessException và không thay đổi trạng thái của B
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.UnsubscribeAsync(userA, endpointOfB, preserveSetting: true));

        var subB = await db.PushSubscriptions.SingleAsync(x => x.Endpoint == endpointOfB);
        Assert.Equal(userB, subB.UserId);
        Assert.True(subB.IsActive);

        // 2. Tầng PushController trả HTTP 403 Forbidden
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(userA);
        var controller = new PushController(service, currentUser.Object);

        var actionResult = await controller.Unsubscribe(
            new PushUnsubscribeRequest(endpointOfB, PreserveSetting: true),
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(actionResult);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }
}
