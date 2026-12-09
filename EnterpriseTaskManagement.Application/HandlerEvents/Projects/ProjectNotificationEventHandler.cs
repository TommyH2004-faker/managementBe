using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Projects;

public sealed class ProjectNotificationEventHandler :
    INotificationHandler<ProjectMemberAddedEvent>,
    INotificationHandler<ProjectMemberRemovedEvent>,
    INotificationHandler<ProjectStatusChangedEvent>,
    INotificationHandler<ProjectUpdatedEvent>
{
    private readonly INotificationService _notificationService;
    private readonly IProjectNotificationRecipientResolver _recipientResolver;
    private readonly ILogger<ProjectNotificationEventHandler> _logger;

    public ProjectNotificationEventHandler(
        INotificationService notificationService,
        IProjectNotificationRecipientResolver recipientResolver,
        ILogger<ProjectNotificationEventHandler> logger)
    {
        _notificationService = notificationService;
        _recipientResolver = recipientResolver;
        _logger = logger;
    }

    public Task Handle(
        ProjectMemberAddedEvent notification,
        CancellationToken cancellationToken)
        => SendToUserAsync(
            notification.ProjectId,
            notification.AddedUserId,
            notification.ActorUserId,
            "Bạn đã được thêm vào dự án",
            $"Bạn đã được thêm vào dự án '{notification.ProjectName}'.",
            "PROJECT_MEMBER_ADDED",
            cancellationToken);

    public async Task Handle(
        ProjectMemberRemovedEvent notification,
        CancellationToken cancellationToken)
    {
        var taskCount = notification.AffectedTaskTitles?.Count ?? 0;
        var taskPreview = taskCount > 0
            ? string.Join(", ", notification.AffectedTaskTitles!.Take(5)) +
              (taskCount > 5 ? $" (+{taskCount - 5} công việc khác)" : "")
            : string.Empty;

        var removedUserMessage = taskCount == 0
            ? $"Bạn đã được gỡ khỏi dự án '{notification.ProjectName}'."
            : string.Equals(notification.TaskAction, "Reassign", StringComparison.OrdinalIgnoreCase)
                ? $"Bạn đã được gỡ khỏi dự án '{notification.ProjectName}'. {taskCount} công việc chưa hoàn thành của bạn đã được chuyển giao cho {notification.ReassignedToName ?? "thành viên khác"}."
                : $"Bạn đã được gỡ khỏi dự án '{notification.ProjectName}'. {taskCount} công việc chưa hoàn thành của bạn đã được hủy phân công.";

        await SendToUserAsync(
            notification.ProjectId,
            notification.RemovedUserId,
            notification.ActorUserId,
            "Bạn đã được gỡ khỏi dự án",
            removedUserMessage,
            "PROJECT_MEMBER_REMOVED",
            cancellationToken,
            excludeSender: false);

        // Gửi thông báo tổng kết cho Quản lý dự án (PM) kèm danh sách task đã chuyển giao / bỏ gán
        if (notification.ProjectManagerUserId.HasValue &&
            notification.ProjectManagerUserId.Value != Guid.Empty &&
            notification.ProjectManagerUserId.Value != notification.RemovedUserId)
        {
            var memberDisplay = !string.IsNullOrWhiteSpace(notification.RemovedMemberName)
                ? notification.RemovedMemberName
                : "Một thành viên";

            var pmMessage = taskCount == 0
                ? $"{memberDisplay} đã được gỡ khỏi dự án '{notification.ProjectName}' (không có công việc chưa hoàn thành)."
                : string.Equals(notification.TaskAction, "Reassign", StringComparison.OrdinalIgnoreCase)
                    ? $"{memberDisplay} đã được gỡ khỏi dự án '{notification.ProjectName}'. Đã chuyển giao {taskCount} công việc cho {notification.ReassignedToName ?? "thành viên dự án"}: {taskPreview}."
                    : $"{memberDisplay} đã được gỡ khỏi dự án '{notification.ProjectName}'. Đã bỏ gán {taskCount} công việc chưa hoàn thành: {taskPreview}.";

            await SendToUserAsync(
                notification.ProjectId,
                notification.ProjectManagerUserId.Value,
                notification.ActorUserId,
                "Đã gỡ thành viên khỏi dự án",
                pmMessage,
                "PROJECT_MEMBER_REMOVED_PM",
                cancellationToken,
                excludeSender: false);
        }
    }

    private static string TranslateProjectStatus(string status) => status switch
    {
        "Planning" => "Đang lên kế hoạch",
        "Active" => "Đang hoạt động",
        "OnHold" => "Tạm dừng",
        "Completed" => "Đã hoàn thành",
        "Cancelled" => "Đã hủy",
        _ => status
    };

    public async Task Handle(
        ProjectStatusChangedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            var recipients = await _recipientResolver.ResolveActiveMembersAsync(
                notification.ProjectId,
                notification.ActorUserId,
                cancellationToken);

            var isActivatedFromPlanning =
                string.Equals(notification.FromStatus, "Planning", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(notification.ToStatus, "Active", StringComparison.OrdinalIgnoreCase);

            var isReturnedToPlanning =
                string.Equals(notification.ToStatus, "Planning", StringComparison.OrdinalIgnoreCase);

            var title = isActivatedFromPlanning
                ? "Dự án đã được kích hoạt hoạt động"
                : isReturnedToPlanning
                    ? "Dự án đã chuyển về Đang lên kế hoạch"
                    : "Trạng thái dự án đã thay đổi";

            var content = isActivatedFromPlanning
                ? $"Quản lý dự án đã kích hoạt dự án '{notification.ProjectName}'. Bạn đã có thể bắt đầu thực hiện và kéo chuyển tiến độ các công việc."
                : isReturnedToPlanning
                    ? $"Dự án '{notification.ProjectName}' đã được đưa về trạng thái Đang lên kế hoạch. Các công việc hiện có được giữ nguyên; tạm khóa kéo thả sang Đang thực hiện/Chờ duyệt/Hoàn thành cho đến khi dự án được kích hoạt lại."
                    : $"Dự án '{notification.ProjectName}' đã chuyển từ trạng thái {TranslateProjectStatus(notification.FromStatus)} sang {TranslateProjectStatus(notification.ToStatus)}.";

            await _notificationService.SendToUsersAsync(
                title,
                content,
                NotificationType.Project,
                isActivatedFromPlanning ? NotificationPriority.High : NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                projectId: notification.ProjectId,
                notificationCode: "PROJECT_STATUS_CHANGED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project status change for {ProjectId}", notification.ProjectId);
        }
    }

    public async Task Handle(
        ProjectUpdatedEvent notification,
        CancellationToken cancellationToken)
    {
        try
        {
            if (notification.FieldChanges is null || notification.FieldChanges.Count == 0)
                return;

            var recipients = await _recipientResolver.ResolveActiveMembersAsync(
                notification.ProjectId,
                notification.ActorUserId,
                cancellationToken);

            if (recipients.Count == 0)
                return;

            var summary = string.Join("; ", notification.FieldChanges.Select(c => $"{c.Field}: {c.OldValue} → {c.NewValue}"));
            var isImportantChange = notification.FieldChanges.Any(c =>
                c.Field.Contains("kết thúc", StringComparison.OrdinalIgnoreCase) ||
                c.Field.Contains("Quản lý", StringComparison.OrdinalIgnoreCase));

            await _notificationService.SendToUsersAsync(
                "Dự án đã được cập nhật",
                $"Dự án '{notification.ProjectName}' có cập nhật: {summary}.",
                NotificationType.Project,
                isImportantChange ? NotificationPriority.High : NotificationPriority.Normal,
                notification.ActorUserId,
                recipients,
                projectId: notification.ProjectId,
                notificationCode: "PROJECT_UPDATED",
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project update for {ProjectId}", notification.ProjectId);
        }
    }

    private async Task SendToUserAsync(
        Guid projectId,
        Guid recipientUserId,
        Guid actorUserId,
        string title,
        string content,
        string code,
        CancellationToken cancellationToken,
        bool excludeSender = true)
    {
        try
        {
            await _notificationService.SendToUsersAsync(
                title,
                content,
                NotificationType.Project,
                NotificationPriority.Normal,
                actorUserId,
                new[] { recipientUserId },
                projectId: projectId,
                notificationCode: code,
                excludeSender: excludeSender,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify project event {Code} for {ProjectId}", code, projectId);
        }
    }
}
