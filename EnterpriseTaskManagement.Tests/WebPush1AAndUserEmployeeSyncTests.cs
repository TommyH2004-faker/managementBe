using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;
using EnterpriseTaskManagement.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace EnterpriseTaskManagement.Tests;

public sealed class WebPush1AAndUserEmployeeSyncTests
{
    private static ApplicationDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"webpush_1a_{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            NullLogger<ApplicationDbContext>.Instance,
            new Mock<ICurrentUser>().Object);
    }

    private static async Task<(ApplicationDbContext Db, Guid RecipientId)> SeedOfflineRecipientAsync(bool withActivePush)
    {
        var db = CreateInMemoryDb();
        var user = User.Register(
            Username.Create("nv_push01").Value!,
            Email.Create("nv.push01@gmail.com").Value!,
            PasswordCredential.Create("hash-val", "BCrypt"),
            "Nguyen",
            "An",
            Gender.Male).Value!;
        user.Status = UserStatus.Active;
        await db.Users.AddAsync(user);

        var setting = NotificationSetting.Create(user.Id);
        setting.Update(email: true, push: true, sms: false, reminder: true, project: true, mention: true);
        await db.NotificationSettings.AddAsync(setting);

        if (withActivePush)
        {
            var sub = PushSubscription.Create(user.Id, "https://push.example.com/sub/1", "p256dh-key", "auth-key", "Chrome").Value!;
            await db.PushSubscriptions.AddAsync(sub);
        }

        await db.SaveChangesAsync();
        return (db, user.Id);
    }

    private static NotificationService CreateNotificationService(
        ApplicationDbContext db,
        bool pushDelivered,
        bool webPushEnabled = true)
    {
        var notifRepo = new Mock<INotificationRepository>();
        notifRepo.Setup(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .Returns((Notification n, CancellationToken ct) => db.Notifications.AddAsync(n, ct).AsTask());
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => db.SaveChangesAsync(ct));

        var notifier = new Mock<INotificationNotifier>();

        var webPush = new Mock<IWebPushService>();
        webPush.Setup(x => x.ShouldSendPush(It.IsAny<string?>())).Returns(true);
        webPush
            .Setup(x => x.SendPushPayloadAsync(It.IsAny<Guid>(), It.IsAny<WebPushPayload>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pushDelivered);

        var presence = new Mock<IUserPresenceTracker>();
        presence.Setup(x => x.IsUserOnline(It.IsAny<Guid>())).Returns(false);

        return new NotificationService(
            db,
            notifRepo.Object,
            notifier.Object,
            webPush.Object,
            uow.Object,
            NullLogger<NotificationService>.Instance,
            Options.Create(new WebPushOptions { Enabled = webPushEnabled, PublicKey = "pub", PrivateKey = "priv" }),
            presence.Object,
            Options.Create(new NotificationOptions { EmailEnabled = true }));
    }

    [Fact]
    public async Task WebPush1A_OfflineWithActivePush_NonDeadline_SkipsEmailWhenPushSucceeds()
    {
        var (db, recipientId) = await SeedOfflineRecipientAsync(withActivePush: true);
        await using var _ = db;
        var service = CreateNotificationService(db, pushDelivered: true);

        await service.SendToUsersAsync(
            "Bạn được giao việc mới",
            "Task A",
            NotificationType.Assignment,
            NotificationPriority.Normal,
            Guid.NewGuid(),
            new[] { recipientId },
            taskId: Guid.NewGuid(),
            notificationCode: "TASK_ASSIGNED");

        var outboxCount = await db.OutboxMessages.CountAsync();
        Assert.Equal(0, outboxCount);
    }

    [Fact]
    public async Task WebPush1A_OfflineWithActivePush_FallsBackToEmailWhenPushFails()
    {
        var (db, recipientId) = await SeedOfflineRecipientAsync(withActivePush: true);
        await using var _ = db;
        var service = CreateNotificationService(db, pushDelivered: false);

        await service.SendToUsersAsync(
            "Bạn được giao việc mới",
            "Task B",
            NotificationType.Assignment,
            NotificationPriority.Normal,
            Guid.NewGuid(),
            new[] { recipientId },
            taskId: Guid.NewGuid(),
            notificationCode: "TASK_ASSIGNED");

        var outboxCount = await db.OutboxMessages.CountAsync();
        Assert.Equal(1, outboxCount);
    }

    [Fact]
    public async Task WebPush1A_OfflineWithActivePush_DeadlineNotification_StillQueuesEmail()
    {
        var (db, recipientId) = await SeedOfflineRecipientAsync(withActivePush: true);
        await using var _ = db;
        var service = CreateNotificationService(db, pushDelivered: true);

        await service.SendToUsersAsync(
            "Công việc đã quá hạn",
            "Task C",
            NotificationType.Deadline,
            NotificationPriority.High,
            Guid.NewGuid(),
            new[] { recipientId },
            taskId: Guid.NewGuid(),
            notificationCode: "TASK_OVERDUE");

        var outboxCount = await db.OutboxMessages.CountAsync();
        Assert.Equal(1, outboxCount);
    }

    [Fact]
    public async Task WebPush1A_OfflineWithoutPushSubscription_QueuesEmailNormally()
    {
        var (db, recipientId) = await SeedOfflineRecipientAsync(withActivePush: false);
        await using var _ = db;
        var service = CreateNotificationService(db, pushDelivered: false);

        await service.SendToUsersAsync(
            "Bạn được giao việc mới",
            "Task D",
            NotificationType.Assignment,
            NotificationPriority.Normal,
            Guid.NewGuid(),
            new[] { recipientId },
            taskId: Guid.NewGuid(),
            notificationCode: "TASK_ASSIGNED");

        var outboxCount = await db.OutboxMessages.CountAsync();
        Assert.Equal(1, outboxCount);
    }

    [Fact]
    public async Task PostgreSql_Trigger_SyncsUserChangesToEmployeeProfileAutomatically()
    {
        var connStr = Environment.GetEnvironmentVariable("ETM_TEST_POSTGRES_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(connStr))
            return;

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connStr, o => o.UseVector())
            .Options;

        await using var db = new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            NullLogger<ApplicationDbContext>.Instance,
            new Mock<ICurrentUser>().Object);
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var suffixUpper = suffix.ToUpperInvariant();
        var dept = Department.Create($"D{suffixUpper}", $"Dept {suffix}", "Test", true).Value!;
        var pos = Position.Create($"P{suffixUpper}", $"Pos {suffix}", "Test").Value!;
        var user = User.Register(
            Username.Create($"usr{suffix}").Value!,
            Email.Create($"before{suffix}@gmail.com").Value!,
            PasswordCredential.Create("hash-val", "BCrypt"),
            "Tran",
            "Cu",
            Gender.Male).Value!;
        user.Status = UserStatus.Active;

        await db.Departments.AddAsync(dept);
        await db.Positions.AddAsync(pos);
        await db.Users.AddAsync(user);
        await db.SaveChangesAsync();

        var emp = EmployeeProfile.Create(user.Id, $"EMP{suffix}", "Tran Cu", $"before{suffix}@gmail.com", dept.Id, pos.Id).Value!;
        await db.EmployeeProfiles.AddAsync(emp);
        await db.SaveChangesAsync();

        try
        {
            // Sửa trực tiếp bảng Users bằng SQL (mô phỏng sửa trực tiếp DB)
            var newEmail = $"after{suffix}@gmail.com";
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""UPDATE "Users" SET "Email" = {newEmail}, "FirstName" = {"Nguyen"}, "LastName" = {"Moi"}, "Status" = {"Locked"} WHERE "Id" = {user.Id}""");

            db.ChangeTracker.Clear();
            var syncedEmp = await db.EmployeeProfiles.IgnoreQueryFilters().AsNoTracking().FirstAsync(x => x.UserId == user.Id);
            Assert.Equal(newEmail, syncedEmp.Email);
            Assert.Equal("Nguyen Moi", syncedEmp.FullName);
            Assert.False(syncedEmp.IsActive);

            // Mở lại Active -> EmployeeProfile.IsActive tự bật lại true
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""UPDATE "Users" SET "Status" = {"Active"} WHERE "Id" = {user.Id}""");

            db.ChangeTracker.Clear();
            var reactivatedEmp = await db.EmployeeProfiles.IgnoreQueryFilters().AsNoTracking().FirstAsync(x => x.UserId == user.Id);
            Assert.True(reactivatedEmp.IsActive);

            // Kiểm chứng khóa ngoại TaskAssignments.TaskId -> TaskItems.Include(x => x.Assignees) tải đúng người thực hiện vừa gán sau khi tạo task
            var project = Domain.Entities.ProjectManagement.Project.Create(
                $"PRJ{suffixUpper}",
                $"Proj {suffix}",
                "Desc",
                dept.Id,
                user.Id,
                DateTime.UtcNow.Date,
                DateTime.UtcNow.Date.AddDays(10),
                Domain.Enums.ProjectManagementEnum.ProjectPriority.Medium).Value!;
            var board = Domain.Entities.Kanban.KanbanBoard.Create(project.Id, "Main", "Board").Value!;
            var col = Domain.Entities.Kanban.KanbanColumn.Create(board.Id, "Todo", Domain.Enums.KanbanEnum.ColumnType.Todo, 10).Value!;
            var task = Domain.Entities.TaskManagement.TaskItem.Create(
                project.Id,
                board.Id,
                col.Id,
                "Test Assign Task",
                "Desc",
                Domain.Enums.TaskManagementEnum.TaskType.Task,
                Domain.Enums.TaskManagementEnum.TaskPriority.Medium,
                user.Id,
                null,
                null).Value!;

            await db.Projects.AddAsync(project);
            await db.KanbanBoards.AddAsync(board);
            await db.KanbanColumns.AddAsync(col);
            await db.TaskItems.AddAsync(task);
            await db.SaveChangesAsync();

            // Gán người thực hiện qua bảng TaskAssignments giống hệt AssignTaskCommandHandle
            var standaloneAssignment = Domain.Entities.TaskManagement.TaskAssignment.Create(task.Id, user.Id, user.Id).Value!;
            await db.TaskAssignments.AddAsync(standaloneAssignment);
            await db.SaveChangesAsync();

            db.ChangeTracker.Clear();
            var reloadedTask = await db.TaskItems
                .AsNoTracking()
                .Include(x => x.Assignees)
                .FirstAsync(x => x.Id == task.Id);

            Assert.Single(reloadedTask.Assignees);
            Assert.Equal(user.Id, reloadedTask.Assignees.First().EmployeeId);

            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "TaskItems" WHERE "Id" = {task.Id}""");
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "KanbanColumns" WHERE "Id" = {col.Id}""");
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "KanbanBoards" WHERE "Id" = {board.Id}""");
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "Projects" WHERE "Id" = {project.Id}""");
        }
        finally
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "EmployeeProfiles" WHERE "Id" = {emp.Id}""");
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "Users" WHERE "Id" = {user.Id}""");
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "Positions" WHERE "Id" = {pos.Id}""");
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "Departments" WHERE "Id" = {dept.Id}""");
        }
    }
}
