using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Repositories;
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

        var tasks = await db.TaskItems
            .AsNoTracking()
            .Where(x =>
                x.DueDate.HasValue &&
                x.DueDate.Value > now &&
                x.DueDate.Value <= dueSoonUntil &&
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
            var senderUserId = task.ReporterId;
            if (senderUserId == Guid.Empty)
            {
                _logger.LogWarning(
                    "Skipping due-soon notification for task {TaskId}: ReporterId is empty.",
                    task.Id);
                continue;
            }

            var recipients = await taskRecipients.ResolveAsync(
                task.Id,
                Guid.Empty,
                cancellationToken);

            var dueFormatted = NotificationTimeFormatter.FormatDateTime(task.DueDate!.Value, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Task sắp đến hạn",
                $"Task '{task.Title}' sẽ đến hạn vào {dueFormatted}.",
                NotificationType.Deadline,
                NotificationPriority.High,
                senderUserId,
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
                x.DueDate.Value <= now &&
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
            if (task.ReporterId == Guid.Empty)
            {
                _logger.LogWarning(
                    "Skipping overdue notification for task {TaskId}: ReporterId is empty.",
                    task.Id);
                continue;
            }

            var recipients = await taskRecipients.ResolveAsync(
                task.Id,
                Guid.Empty,
                cancellationToken);

            var overdueFormatted = NotificationTimeFormatter.FormatDateTime(task.DueDate!.Value, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Task đã quá hạn",
                $"Task '{task.Title}' đã quá hạn từ {overdueFormatted}.",
                NotificationType.Deadline,
                NotificationPriority.High,
                task.ReporterId,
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
        var overdueProjects = await db.Projects
            .Where(x =>
                x.EndDate.HasValue &&
                x.EndDate.Value <= now &&
                x.Status == ProjectStatus.Active)
            .ToListAsync(cancellationToken);

        foreach (var project in overdueProjects)
        {
            var managerUserId = project.ManagerId;
            if (managerUserId == Guid.Empty)
            {
                continue;
            }

            var memberUserIds = await recipients.ResolveActiveMembersAsync(
                project.Id,
                managerUserId,
                cancellationToken);

            var dateKey = now.ToString("yyyy-MM-dd");
            var projectOverdueFormatted = NotificationTimeFormatter.FormatDate(project.EndDate, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Dự án đã quá hạn kết thúc",
                $"Dự án '{project.Name}' đã quá thời hạn kết thúc từ {projectOverdueFormatted}. Vui lòng cập nhật tiến độ hoặc gia hạn dự án.",
                NotificationType.Project,
                NotificationPriority.High,
                managerUserId,
                memberUserIds.Append(managerUserId),
                projectId: project.Id,
                notificationCode: "PROJECT_OVERDUE",
                deduplicationKey: $"PROJECT:{project.Id}:OVERDUE:{dateKey}",
                excludeSender: false,
                cancellationToken: cancellationToken);
        }

        var projectsDueSoon = await db.Projects
            .AsNoTracking()
            .Where(x =>
                x.EndDate.HasValue &&
                x.EndDate.Value > now &&
                x.EndDate.Value <= now.AddHours(Math.Max(1, _options.DueSoonHours)) &&
                x.Status != ProjectStatus.Completed &&
                x.Status != ProjectStatus.Cancelled)
            .Select(x => new { x.Id, x.Name, x.EndDate, x.ManagerId })
            .ToListAsync(cancellationToken);

        foreach (var project in projectsDueSoon)
        {
            var managerUserId = project.ManagerId;
            if (managerUserId == Guid.Empty)
                continue;

            var memberUserIds = await recipients.ResolveActiveMembersAsync(
                project.Id,
                managerUserId,
                cancellationToken);

            var projectDueSoonFormatted = NotificationTimeFormatter.FormatDateTime(project.EndDate!.Value, _notificationOptions.DisplayTimeZone);
            await notifications.SendToUsersAsync(
                "Dự án sắp hết hạn",
                $"Dự án '{project.Name}' sẽ hết hạn vào {projectDueSoonFormatted}.",
                NotificationType.Deadline,
                NotificationPriority.High,
                managerUserId,
                memberUserIds.Append(managerUserId),
                projectId: project.Id,
                notificationCode: "PROJECT_DUE_SOON",
                deduplicationKey: $"PROJECT:{project.Id}:DUE_SOON:{project.EndDate:O}",
                excludeSender: false,
                cancellationToken: cancellationToken);
        }
    }
}
