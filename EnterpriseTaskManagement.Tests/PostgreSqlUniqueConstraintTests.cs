using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Npgsql;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Kiểm thử tích hợp trực tiếp trên PostgreSQL thật (không dùng EF InMemory) để xác minh
/// các ràng buộc UNIQUE INDEX ở tầng cơ sở dữ liệu:
/// 1. IX_PushSubscriptions_Endpoint (unique toàn cục trên Endpoint)
/// 2. IX_Notifications_DeduplicationKey (partial unique khi DeduplicationKey IS NOT NULL)
/// Mọi test đều chạy trong transaction và ROLLBACK ở khối finally để không lưu dữ liệu rác.
/// </summary>
public sealed class PostgreSqlUniqueConstraintTests
{
    private static string ResolveConnectionString()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EnterpriseTaskManagement.API", "appsettings.json")))
        {
            dir = dir.Parent;
        }

        if (dir is null)
            throw new InvalidOperationException("Không tìm thấy thư mục gốc chứa EnterpriseTaskManagement.API.");

        var apiDir = Path.Combine(dir.FullName, "EnterpriseTaskManagement.API");
        foreach (var fileName in new[] { "appsettings.Development.json", "appsettings.json" })
        {
            var path = Path.Combine(apiDir, fileName);
            if (!File.Exists(path)) continue;

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var csElem) &&
                csElem.TryGetProperty("DefaultConnection", out var connElem))
            {
                var conn = connElem.GetString();
                if (!string.IsNullOrWhiteSpace(conn))
                    return conn;
            }
        }

        throw new InvalidOperationException("Không tìm thấy ConnectionStrings:DefaultConnection để kiểm thử PostgreSQL.");
    }

    private static ApplicationDbContext CreateRealPostgresDb()
    {
        var cs = ResolveConnectionString();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(cs)
            .Options;

        return new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    [Fact(Skip = "S12: Web Push đã tắt mặc định (WebPush:Enabled=false), giữ bảng PushSubscriptions để xóa sau")]
    public async Task PostgreSql_PushSubscriptions_UniqueEndpointIndex_BlocksDuplicateInsert_AndUpsertTransfersOwner()
    {
        var uniqueEndpoint = $"https://push.pg-test.local/ep/{Guid.NewGuid():N}";
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        // 1. Chèn trực tiếp 2 bản ghi trùng Endpoint -> PostgreSQL phải ném 23505 (IX_PushSubscriptions_Endpoint)
        await using (var db = CreateRealPostgresDb())
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            try
            {
                var sub1 = PushSubscription.Create(userA, uniqueEndpoint, "p256-1", "auth-1", "TestUA").Value!;
                var sub2 = PushSubscription.Create(userB, uniqueEndpoint, "p256-2", "auth-2", "TestUA").Value!;
                db.PushSubscriptions.AddRange(sub1, sub2);

                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                var pgEx = Assert.IsType<PostgresException>(ex.GetBaseException());
                Assert.Equal(PostgresErrorCodes.UniqueViolation, pgEx.SqlState);
                Assert.Equal("IX_PushSubscriptions_Endpoint", pgEx.ConstraintName);
            }
            finally
            {
                await tx.RollbackAsync();
            }
        }

        // 2. Dùng WebPushService.SaveSubscriptionAsync (upsert) cho 2 user khác nhau trên PostgreSQL thật
        await using (var db = CreateRealPostgresDb())
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            try
            {
                var existingUsers = await db.Users.AsNoTracking().Select(u => u.Id).Take(2).ToListAsync();
                Assert.True(existingUsers.Count >= 2, "DB beepm cần có ít nhất 2 user để kiểm thử FK NotificationSettings.");
                var realUserA = existingUsers[0];
                var realUserB = existingUsers[1];

                var service = new WebPushService(
                    db,
                    new Mock<IWebPushTransport>().Object,
                    Options.Create(new WebPushOptions { PublicKey = "PUB", PrivateKey = "PRIV", Subject = "mailto:t@l" }),
                    new Mock<ILogger<WebPushService>>().Object);

                await service.SaveSubscriptionAsync(realUserA, uniqueEndpoint, "key-a", "auth-a", "Chrome");
                await service.SaveSubscriptionAsync(realUserB, uniqueEndpoint, "key-b", "auth-b", "Chrome");

                var records = await db.PushSubscriptions
                    .Where(x => x.Endpoint == uniqueEndpoint)
                    .ToListAsync();

                Assert.Single(records);
                Assert.Equal(realUserB, records[0].UserId);
                Assert.Equal("key-b", records[0].P256dh);
                Assert.True(records[0].IsActive);
            }
            finally
            {
                await tx.RollbackAsync();
            }
        }
    }

    [Fact]
    public async Task PostgreSql_Notifications_UniqueDeduplicationKeyIndex_BlocksDuplicateNonNull_AllowsNull_AndServiceHandlesGracefully()
    {
        var dedupKey = $"PG_TEST_DEDUP:{Guid.NewGuid():N}";

        // 1. Chèn 2 thông báo trùng DeduplicationKey (non-null) -> PostgreSQL phải ném 23505 (IX_Notifications_DeduplicationKey)
        await using (var db = CreateRealPostgresDb())
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            try
            {
                var actorId = await db.Users.AsNoTracking().Select(u => u.Id).FirstAsync();

                var n1 = Notification.Create("T1", "C1", NotificationType.Task, NotificationPriority.Normal, actorId).Value!;
                n1.SetDeduplicationKey(dedupKey);
                var n2 = Notification.Create("T2", "C2", NotificationType.Task, NotificationPriority.Normal, actorId).Value!;
                n2.SetDeduplicationKey(dedupKey);

                db.Notifications.AddRange(n1, n2);
                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
                var pgEx = Assert.IsType<PostgresException>(ex.GetBaseException());
                Assert.Equal(PostgresErrorCodes.UniqueViolation, pgEx.SqlState);
                Assert.Equal("IX_Notifications_DeduplicationKey", pgEx.ConstraintName);
            }
            finally
            {
                await tx.RollbackAsync();
            }
        }

        // 2. Chèn 2 thông báo đều có DeduplicationKey = NULL -> được phép (partial unique index WHERE DeduplicationKey IS NOT NULL)
        await using (var db = CreateRealPostgresDb())
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            try
            {
                var actorId = await db.Users.AsNoTracking().Select(u => u.Id).FirstAsync();

                var n1 = Notification.Create("Null1", "C1", NotificationType.Task, NotificationPriority.Normal, actorId).Value!;
                var n2 = Notification.Create("Null2", "C2", NotificationType.Task, NotificationPriority.Normal, actorId).Value!;

                db.Notifications.AddRange(n1, n2);
                await db.SaveChangesAsync();

                var count = await db.Notifications.CountAsync(x => x.Id == n1.Id || x.Id == n2.Id);
                Assert.Equal(2, count);
            }
            finally
            {
                await tx.RollbackAsync();
            }
        }

        // 3. NotificationService gửi 2 lần với cùng DeduplicationKey trên PostgreSQL thật -> chỉ lưu 1 bản ghi, không lỗi
        await using (var db = CreateRealPostgresDb())
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            try
            {
                var users = await db.Users.AsNoTracking().Select(u => u.Id).Take(2).ToListAsync();
                Assert.True(users.Count >= 2);
                var senderId = users[0];
                var recipientId = users[1];

                var notifRepo = new Mock<INotificationRepository>();
                notifRepo.Setup(r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
                    .Callback<Notification, CancellationToken>((n, _) => db.Notifications.Add(n))
                    .Returns(Task.CompletedTask);

                var uow = new Mock<IUnitOfWork>();
                uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
                    .Returns(() => db.SaveChangesAsync());

                var service = new NotificationService(
                    db,
                    notifRepo.Object,
                    new Mock<INotificationNotifier>().Object,
                    new Mock<IWebPushService>().Object,
                    uow.Object,
                    new Mock<ILogger<NotificationService>>().Object);

                await service.SendToUsersAsync(
                    "Tiêu đề", "Nội dung", NotificationType.Assignment, NotificationPriority.High,
                    senderId, new[] { recipientId }, notificationCode: "TASK_ASSIGNED", deduplicationKey: dedupKey);

                await service.SendToUsersAsync(
                    "Tiêu đề", "Nội dung", NotificationType.Assignment, NotificationPriority.High,
                    senderId, new[] { recipientId }, notificationCode: "TASK_ASSIGNED", deduplicationKey: dedupKey);

                var count = await db.Notifications.CountAsync(x => x.DeduplicationKey == dedupKey);
                Assert.Equal(1, count);
            }
            finally
            {
                await tx.RollbackAsync();
            }
        }
    }
}
