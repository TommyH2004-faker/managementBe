using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Infrastructure.BackgroundServices;

public sealed class DeadlineNotificationService : BackgroundService
{
    /// <summary>ID người gửi đại diện cho Hệ thống (không liên kết EmployeeProfile nên UI hiển thị "Hệ thống").</summary>
    public static readonly Guid SystemSenderUserId = new("00000000-0000-0000-0000-000000000001");

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DeadlineNotificationService> _logger;
    private readonly DeadlineNotificationOptions _options;
    private readonly NotificationOptions _notificationOptions;

    public DeadlineNotificationService(
        IServiceProvider serviceProvider,
        IOptions<DeadlineNotificationOptions> options,
        ILogger<DeadlineNotificationService> logger,
        IOptions<NotificationOptions>? notificationOptions = null)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;
        _notificationOptions = notificationOptions?.Value ?? new NotificationOptions();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Deadline notification service is disabled.");
            return;
        }

        _logger.LogInformation(
            "Deadline notification service started. Polling every {PollingMilliseconds} ms; due-soon window is {DueSoonHours} hours.",
            _options.PollingMilliseconds,
            _options.DueSoonHours);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Deadline notification processing failed.");
            }

            try
            {
                await Task.Delay(_options.PollingMilliseconds, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var audit = scope.ServiceProvider.GetRequiredService<IAuditTrail>();
        var activity = scope.ServiceProvider.GetRequiredService<IActivityTrail>();
        var projectRecipients = scope.ServiceProvider.GetRequiredService<IProjectNotificationRecipientResolver>();
        var taskRecipients = scope.ServiceProvider.GetRequiredService<ITaskNotificationRecipientResolver>();
        var now = DateTime.UtcNow;
        var dueSoonUntil = now.AddHours(Math.Max(1, _options.DueSoonHours));

        _logger.LogDebug(
            "Processing deadline notifications at {NowUtc}; due-soon window ends at {DueSoonUntilUtc}.",
            now,
            dueSoonUntil);

        await ProcessOverdueProjectsAsync(
            db,
            notifications,
            projectRecipients,
            audit,
            activity,
            now,
            cancellationToken);

        var todayVnUtc = VietnamTime.GetTodayUtc(now);
        var dueSoonEndUtc = todayVnUtc.AddHours(Math.Max(1, _options.DueSoonHours));

        var tasks = await db.TaskItems
            .AsNoTracking()
            .Where(x =>
                x.DueDate.HasValue &&
                x.DueDate.Value >= todayVnUtc &&
                x.DueDate.Value <= dueSoonEndUtc &&
                x.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done &&
                !x.IsArchived &&
                !x.IsDeleted &&
                db.Projects.Any(project =>
                    project.Id == x.ProjectId &&
                    project.Status != ProjectStatus.Completed &&
                    project.Status != ProjectStatus.Cancelled))
            .Select(x => new
            {
                x.Id,
                x.ProjectId,
                x.BoardId,
                x.Title,
                x.ReporterId,
                x.DueDate
            })
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Found {TaskCount} tasks due within the configured window.", tasks.Count);

        foreach (var task in tasks)
        {
            var recipients = await taskRecipients.ResolveAsync(
                task.Id,
                Guid.Empty,
                cancellationToken);

            if (recipients.Count == 0)
                continue;

            var dueFormatted = NotificationTimeFormatter.FormatDateTime(task.DueDate!.Value, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Công việc sắp đến hạn",
                $"Công việc '{task.Title}' sẽ đến hạn vào {dueFormatted}.",
                NotificationType.Deadline,
                NotificationPriority.High,
                SystemSenderUserId,
                recipients,
                task.Id,
                projectId: task.ProjectId,
                boardId: task.BoardId,
                notificationCode: "TASK_DUE_SOON",
                deduplicationKey: $"TASK:{task.Id}:DUE_SOON:{task.DueDate:O}",
                excludeSender: false,
                cancellationToken: cancellationToken);
        }

        var overdueTasks = await db.TaskItems
            .AsNoTracking()
            .Where(x =>
                x.DueDate.HasValue &&
                x.DueDate.Value < todayVnUtc &&
                x.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done &&
                !x.IsArchived &&
                !x.IsDeleted &&
                db.Projects.Any(project =>
                    project.Id == x.ProjectId &&
                    project.Status != ProjectStatus.Completed &&
                    project.Status != ProjectStatus.Cancelled))
            .Select(x => new
            {
                x.Id,
                x.ProjectId,
                x.BoardId,
                x.Title,
                x.ReporterId,
                x.DueDate
            })
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Found {TaskCount} overdue tasks.", overdueTasks.Count);

        foreach (var task in overdueTasks)
        {
            var recipients = await taskRecipients.ResolveAsync(
                task.Id,
                Guid.Empty,
                cancellationToken);

            if (recipients.Count == 0)
                continue;

            var overdueFormatted = NotificationTimeFormatter.FormatDateTime(task.DueDate!.Value, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Công việc đã quá hạn",
                $"Công việc '{task.Title}' đã quá hạn từ {overdueFormatted}.",
                NotificationType.Deadline,
                NotificationPriority.High,
                SystemSenderUserId,
                recipients,
                task.Id,
                projectId: task.ProjectId,
                boardId: task.BoardId,
                notificationCode: "TASK_OVERDUE",
                deduplicationKey: $"TASK:{task.Id}:OVERDUE:{task.DueDate:O}",
                excludeSender: false,
                cancellationToken: cancellationToken);
        }
    }

    private async Task ProcessOverdueProjectsAsync(
        ApplicationDbContext db,
        INotificationService notifications,
        IProjectNotificationRecipientResolver recipients,
        IAuditTrail audit,
        IActivityTrail activity,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var todayVnUtc = VietnamTime.GetTodayUtc(now);
        var overdueProjects = await db.Projects
            .Where(x =>
                x.EndDate.HasValue &&
                x.EndDate.Value < todayVnUtc &&
                x.Status == ProjectStatus.Active)
            .ToListAsync(cancellationToken);

        foreach (var project in overdueProjects)
        {
            var memberUserIds = await recipients.ResolveActiveMembersAsync(
                project.Id,
                Guid.Empty,
                cancellationToken);

            if (memberUserIds.Count == 0)
                continue;

            var dateKey = todayVnUtc.ToString("yyyy-MM-dd");
            var projectOverdueFormatted = NotificationTimeFormatter.FormatDate(project.EndDate, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Dự án đã quá hạn kết thúc",
                $"Dự án '{project.Name}' đã quá thời hạn kết thúc từ {projectOverdueFormatted}. Vui lòng cập nhật tiến độ hoặc gia hạn dự án.",
                NotificationType.Deadline,
                NotificationPriority.High,
                SystemSenderUserId,
                memberUserIds,
                projectId: project.Id,
                notificationCode: "PROJECT_OVERDUE",
                deduplicationKey: $"PROJECT:{project.Id}:OVERDUE:{dateKey}",
                excludeSender: false,
                cancellationToken: cancellationToken);
        }

        var projectDueSoonEndUtc = todayVnUtc.AddHours(Math.Max(1, _options.DueSoonHours));
        var projectsDueSoon = await db.Projects
            .AsNoTracking()
            .Where(x =>
                x.EndDate.HasValue &&
                x.EndDate.Value >= todayVnUtc &&
                x.EndDate.Value <= projectDueSoonEndUtc &&
                x.Status != ProjectStatus.Completed &&
                x.Status != ProjectStatus.Cancelled)
            .Select(x => new { x.Id, x.Name, x.EndDate, x.ManagerId })
            .ToListAsync(cancellationToken);

        foreach (var project in projectsDueSoon)
        {
            var memberUserIds = await recipients.ResolveActiveMembersAsync(
                project.Id,
                Guid.Empty,
                cancellationToken);

            if (memberUserIds.Count == 0)
                continue;

            var projectDueSoonFormatted = NotificationTimeFormatter.FormatDateTime(project.EndDate!.Value, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Dự án sắp hết hạn",
                $"Dự án '{project.Name}' sẽ hết hạn vào {projectDueSoonFormatted}.",
                NotificationType.Deadline,
                NotificationPriority.High,
                SystemSenderUserId,
                memberUserIds,
                projectId: project.Id,
                notificationCode: "PROJECT_DUE_SOON",
                deduplicationKey: $"PROJECT:{project.Id}:DUE_SOON:{project.EndDate:O}",
                excludeSender: false,
                cancellationToken: cancellationToken);
        }
    }
}
