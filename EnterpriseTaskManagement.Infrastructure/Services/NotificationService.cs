using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.IntergrationEvent.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Entities.Outbox;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Services;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace EnterpriseTaskManagement.Infrastructure.Services;

public sealed class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationNotifier _notifier;
    private readonly IWebPushService _webPushService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<NotificationService> _logger;
    private readonly WebPushOptions _webPushOptions;
    private readonly IUserPresenceTracker? _presenceTracker;
    private readonly NotificationOptions _notificationOptions;

    public NotificationService(
        ApplicationDbContext db,
        INotificationRepository notificationRepository,
        INotificationNotifier notifier,
        IWebPushService webPushService,
        IUnitOfWork unitOfWork,
        ILogger<NotificationService> logger,
        IOptions<WebPushOptions>? webPushOptions = null,
        IUserPresenceTracker? presenceTracker = null,
        IOptions<NotificationOptions>? notificationOptions = null)
    {
        _db = db;
        _notificationRepository = notificationRepository;
        _notifier = notifier;
        _webPushService = webPushService;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _webPushOptions = webPushOptions?.Value ?? new WebPushOptions();
        _presenceTracker = presenceTracker;
        _notificationOptions = notificationOptions?.Value ?? new NotificationOptions();
    }

    public async Task SendToEmployeesAsync(
        string title,
        string content,
        NotificationType type,
        NotificationPriority priority,
        Guid senderUserId,
        IEnumerable<Guid> recipientEmployeeIds,
        Guid? taskId = null,
        Guid? conversationId = null,
        Guid? messageId = null,
        Guid? projectId = null,
        Guid? boardId = null,
        string? notificationCode = null,
        string? deduplicationKey = null,
        bool excludeSender = true,
        CancellationToken cancellationToken = default)
    {
        var empIds = recipientEmployeeIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (empIds.Count == 0)
            return;

        var userIds = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e =>
                e.IsActive &&
                (empIds.Contains(e.Id) || empIds.Contains(e.UserId)))
            .Select(e => e.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var directUserIds = await _db.Users
            .AsNoTracking()
            .Where(u => empIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        userIds = userIds
            .Concat(directUserIds)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (userIds.Count == 0)
        {
            _logger.LogWarning(
                "No active notification recipients resolved from employee/user IDs. IDs={RecipientIds}",
                string.Join(",", empIds));
            return;
        }

        await SendToUsersAsync(
            title,
            content,
            type,
            priority,
            senderUserId,
            userIds,
            taskId,
            conversationId,
            messageId,
            projectId,
            boardId,
            notificationCode,
            deduplicationKey,
            excludeSender,
            cancellationToken);
    }

    public async Task SendToUsersAsync(
        string title,
        string content,
        NotificationType type,
        NotificationPriority priority,
        Guid senderUserId,
        IEnumerable<Guid> recipientUserIds,
        Guid? taskId = null,
        Guid? conversationId = null,
        Guid? messageId = null,
        Guid? projectId = null,
        Guid? boardId = null,
        string? notificationCode = null,
        string? deduplicationKey = null,
        bool excludeSender = true,
        CancellationToken cancellationToken = default)
    {
        // Loại bỏ người gửi và trùng lặp
        var targetUserIds = recipientUserIds
            .Where(id => id != Guid.Empty && (!excludeSender || id != senderUserId))
            .Distinct()
            .ToList();

        if (targetUserIds.Count == 0)
            return;

        var settings = await _db.NotificationSettings
            .AsNoTracking()
            .Where(x => targetUserIds.Contains(x.UserId))
            .ToDictionaryAsync(x => x.UserId, cancellationToken);

        targetUserIds = targetUserIds
            .Where(userId => NotificationSettingPolicy.IsInAppEnabled(settings.GetValueOrDefault(userId), notificationCode, type))
            .ToList();

        if (targetUserIds.Count == 0)
            return;

        var senderName = await _db.EmployeeProfiles
            .Where(e => e.UserId == senderUserId)
            .Select(e => e.FullName)
            .FirstOrDefaultAsync(cancellationToken);

        var createdNotification = Notification.Create(
            title: title,
            content: content,
            type: type,
            priority: priority,
            createdBy: senderUserId);

        if (createdNotification.IsFailure)
        {
            _logger.LogWarning("Failed to create Notification entity: {Error}", createdNotification.Error);
            return;
        }

        var notification = createdNotification.Value;

        if (taskId.HasValue)
        {
            notification.SetTaskReference(taskId.Value);
        }

        if (projectId.HasValue)
            notification.SetProjectReference(projectId.Value, boardId);

        if (!string.IsNullOrWhiteSpace(notificationCode))
            notification.SetNotificationCode(notificationCode);

        if (!string.IsNullOrWhiteSpace(deduplicationKey))
        {
            var duplicateExists = await _db.Notifications
                .AsNoTracking()
                .AnyAsync(x => x.DeduplicationKey == deduplicationKey, cancellationToken);

            if (duplicateExists)
                return;

            notification.SetDeduplicationKey(deduplicationKey);
        }

        if (conversationId.HasValue && messageId.HasValue)
        {
            notification.SetChatReference(conversationId.Value, messageId.Value);
        }

        foreach (var userId in targetUserIds)
        {
            var recipient = NotificationRecipient.Create(notification.Id, userId);
            if (recipient.IsSuccess)
            {
                notification.AddRecipient(recipient.Value);
            }
        }

        notification.Publish();

        await _notificationRepository.AddAsync(notification, cancellationToken);

        // 1A: Xác định người nhận ngoại tuyến đã bật Web Push active (tránh gửi trùng Email + Web Push)
        var isDeadlineNotification =
            string.Equals(notification.NotificationCode, "TASK_OVERDUE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(notification.NotificationCode, "TASK_DUE_SOON", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(notification.NotificationCode, "PROJECT_OVERDUE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(notification.NotificationCode, "PROJECT_DUE_SOON", StringComparison.OrdinalIgnoreCase);

        var webPushEligibleForNotification =
            _webPushOptions.Enabled &&
            _webPushService.ShouldSendPush(notification.NotificationCode);

        HashSet<Guid> usersWithActivePush = new();
        if (webPushEligibleForNotification)
        {
            var pushEnabledTargetIds = targetUserIds
                .Where(uid =>
                {
                    var setting = settings.GetValueOrDefault(uid);
                    return setting is null || setting.PushNotificationEnabled;
                })
                .ToList();

            if (pushEnabledTargetIds.Count > 0)
            {
                var activePushIds = await _db.PushSubscriptions
                    .AsNoTracking()
                    .Where(p => p.IsActive && pushEnabledTargetIds.Contains(p.UserId))
                    .Select(p => p.UserId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                usersWithActivePush = activePushIds.ToHashSet();
            }
        }

        // Xếp hàng gửi Email qua OutboxMessages (cùng transaction) cho các người nhận đang Offline / đã Logout
        // Phương án 1A: nếu người nhận Offline đã có Web Push active (và không phải nhắc hạn),
        // tạm bỏ qua Email để tránh trùng; nếu Web Push gửi thất bại sẽ fallback gửi Email ở bước dưới.
        var skippedEmailDueToPush = new HashSet<Guid>();
        if (_notificationOptions.EmailEnabled)
        {
            var offlineEmailEligibleIds = targetUserIds
                .Where(uid =>
                    (_presenceTracker is null || !_presenceTracker.IsUserOnline(uid)) &&
                    NotificationSettingPolicy.IsEmailEnabled(
                        settings.GetValueOrDefault(uid),
                        notification.NotificationCode,
                        type))
                .ToList();

            var emailCandidateIds = new List<Guid>(offlineEmailEligibleIds.Count);
            foreach (var uid in offlineEmailEligibleIds)
            {
                if (!isDeadlineNotification && usersWithActivePush.Contains(uid))
                {
                    skippedEmailDueToPush.Add(uid);
                }
                else
                {
                    emailCandidateIds.Add(uid);
                }
            }

            if (emailCandidateIds.Count > 0)
            {
                var activeUsers = await _db.Users
                    .AsNoTracking()
                    .Where(u =>
                        emailCandidateIds.Contains(u.Id) &&
                        !u.IsDeleted &&
                        u.Status == UserStatus.Active)
                    .Select(u => new
                    {
                        u.Id,
                        Email = u.Email.Value,
                        FullName = u.EmployeeProfile != null && !string.IsNullOrWhiteSpace(u.EmployeeProfile.FullName)
                            ? u.EmployeeProfile.FullName
                            : (u.FirstName + " " + u.LastName).Trim()
                    })
                    .ToListAsync(cancellationToken);

                var emailDeepLink = BuildDeepLinkUrl(notification.ProjectId, notification.BoardId, notification.TaskId);

                foreach (var u in activeUsers)
                {
                    if (!NotificationSettingPolicy.IsDeliverableExternalEmail(u.Email))
                        continue;

                    var emailEvent = new NotificationEmailQueuedIntegrationEvent(
                        NotificationId: notification.Id,
                        RecipientUserId: u.Id,
                        RecipientEmail: u.Email,
                        RecipientFullName: u.FullName,
                        Title: notification.Title,
                        Content: notification.Content,
                        DeepLinkPath: emailDeepLink,
                        NotificationCode: notification.NotificationCode,
                        SenderName: senderName,
                        CreatedAtUtc: notification.CreatedAt);

                    var outboxMsg = new OutboxMessage(
                        notification.Id,
                        emailEvent,
                        JsonSerializer.Serialize(emailEvent),
                        notification.DeduplicationKey);

                    await _db.OutboxMessages.AddAsync(outboxMsg, cancellationToken);
                }
            }
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (!string.IsNullOrWhiteSpace(deduplicationKey) &&
                  ex.GetBaseException() is PostgresException postgresException &&
                  postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            _logger.LogInformation(
                "Skipped duplicate notification with deduplication key {DeduplicationKey}.",
                deduplicationKey);
            return;
        }

        var item = new NotificationItem(
            notification.Id,
            notification.Type.ToString(),
            notification.Title,
            notification.Content,
            notification.ConversationId,
            notification.MessageId,
            notification.TaskId,
            senderUserId,
            senderName,
            notification.CreatedAt,
            ProjectId: notification.ProjectId,
            BoardId: notification.BoardId,
            NotificationCode: notification.NotificationCode);

        foreach (var userId in targetUserIds)
        {
            try
            {
                await _notifier.NotificationReceivedAsync(userId, item, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Push realtime notification failed for user {UserId}", userId);
            }
        }

        // S12 + 1A: Chỉ gọi IWebPushService khi WebPush:Enabled = true
        var fallbackEmailUserIds = new List<Guid>();
        if (webPushEligibleForNotification)
        {
            var deepLinkUrl = BuildDeepLinkUrl(notification.ProjectId, notification.BoardId, notification.TaskId);
            var tag = $"{notification.NotificationCode ?? notification.Type.ToString()}:{(notification.TaskId ?? notification.ProjectId ?? notification.Id):N}";
            var pushPayload = new WebPushPayload(
                Title: notification.Title,
                Body: notification.Content,
                Url: deepLinkUrl,
                Tag: tag,
                NotificationId: notification.Id);

            foreach (var userId in targetUserIds)
            {
                var setting = settings.GetValueOrDefault(userId);
                if (setting is not null && !setting.PushNotificationEnabled)
                    continue;

                var delivered = false;
                try
                {
                    delivered = await _webPushService.SendPushPayloadAsync(userId, pushPayload, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Web Push delivery failed for user {UserId}, NotificationId={NotificationId}", userId, notification.Id);
                }

                // 1A fallback: nếu người dùng Offline bị bỏ qua Email để ưu tiên Web Push nhưng push không gửi được, gửi Email bù
                if (!delivered && skippedEmailDueToPush.Contains(userId))
                {
                    fallbackEmailUserIds.Add(userId);
                }
            }
        }

        if (_notificationOptions.EmailEnabled && fallbackEmailUserIds.Count > 0)
        {
            try
            {
                var fallbackUsers = await _db.Users
                    .AsNoTracking()
                    .Where(u =>
                        fallbackEmailUserIds.Contains(u.Id) &&
                        !u.IsDeleted &&
                        u.Status == UserStatus.Active)
                    .Select(u => new
                    {
                        u.Id,
                        Email = u.Email.Value,
                        FullName = u.EmployeeProfile != null && !string.IsNullOrWhiteSpace(u.EmployeeProfile.FullName)
                            ? u.EmployeeProfile.FullName
                            : (u.FirstName + " " + u.LastName).Trim()
                    })
                    .ToListAsync(cancellationToken);

                var fallbackDeepLink = BuildDeepLinkUrl(notification.ProjectId, notification.BoardId, notification.TaskId);
                var enqueuedAny = false;
                foreach (var u in fallbackUsers)
                {
                    if (!NotificationSettingPolicy.IsDeliverableExternalEmail(u.Email))
                        continue;

                    var emailEvent = new NotificationEmailQueuedIntegrationEvent(
                        NotificationId: notification.Id,
                        RecipientUserId: u.Id,
                        RecipientEmail: u.Email,
                        RecipientFullName: u.FullName,
                        Title: notification.Title,
                        Content: notification.Content,
                        DeepLinkPath: fallbackDeepLink,
                        NotificationCode: notification.NotificationCode,
                        SenderName: senderName,
                        CreatedAtUtc: notification.CreatedAt);

                    var outboxMsg = new OutboxMessage(
                        notification.Id,
                        emailEvent,
                        JsonSerializer.Serialize(emailEvent),
                        notification.DeduplicationKey);

                    await _db.OutboxMessages.AddAsync(outboxMsg, cancellationToken);
                    enqueuedAny = true;
                }

                if (enqueuedAny)
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Fallback email enqueue after failed Web Push failed for NotificationId={NotificationId}", notification.Id);
            }
        }
    }

    private static string BuildDeepLinkUrl(Guid? projectId, Guid? boardId, Guid? taskId)
    {
        if (projectId.HasValue && boardId.HasValue && taskId.HasValue)
            return $"/projects/{projectId.Value}/kanban?boardId={boardId.Value}&taskId={taskId.Value}";

        if (projectId.HasValue && taskId.HasValue)
            return $"/projects/{projectId.Value}/kanban?taskId={taskId.Value}";

        if (projectId.HasValue)
            return $"/projects/{projectId.Value}";

        return "/notifications";
    }
}
