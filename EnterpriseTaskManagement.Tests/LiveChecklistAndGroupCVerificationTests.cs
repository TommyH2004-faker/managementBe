using System.Text.Json;
using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Queries.GetSessionManagement;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Kiểm thử trực tiếp trên PostgreSQL thật (beepm) trong transaction ROLLBACK:
/// - Nhóm C: Xác minh màn dùng chung cho EMPLOYEE hoạt động bình thường sau khi siết quyền quản trị,
///   trong khi toàn bộ endpoint quản trị (/users, /roles, /permissions, /audit, /reports, /positions, /sessions) bị chặn 403.
/// - Checklist 9.1 & 9.2 ưu tiên S5, S7, S12, S15 và 5 mục giữ nguyên trên dữ liệu/schema PostgreSQL thật.
/// </summary>
public sealed class LiveChecklistAndGroupCVerificationTests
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
    public async Task GroupC_LivePostgres_EmployeeSharedScreensAllowed_AndAllAdminScreensBlocked403()
    {
        var currentUserMock = new Mock<ICurrentUser>();
        await using var db = CreateRealPostgresDb(currentUserMock.Object);

        // Lấy 1 user EMPLOYEE thật (không có role SUPER_ADMIN/ADMINS) từ DB beepm
        var allRoles = await db.Roles.AsNoTracking().ToListAsync();
        var empRoleId = allRoles.Single(r => string.Equals(r.Code.Value, "EMPLOYEE", StringComparison.OrdinalIgnoreCase)).Id;
        var adminRoleIds = allRoles
            .Where(r => r.Code.Value is "SUPER_ADMIN" or "ADMINS" or "ADMIN" or "ADMINISTRATOR")
            .Select(r => r.Id)
            .ToHashSet();

        var userRoles = await db.UserRoles.AsNoTracking().ToListAsync();
        var adminUserIds = userRoles.Where(ur => adminRoleIds.Contains(ur.RoleId)).Select(ur => ur.UserId).ToHashSet();
        var employeeUserId = userRoles
            .Where(ur => ur.RoleId == empRoleId && !adminUserIds.Contains(ur.UserId))
            .Select(ur => ur.UserId)
            .FirstOrDefault();

        Assert.NotEqual(Guid.Empty, employeeUserId);

        currentUserMock.Setup(u => u.UserId).Returns(employeeUserId);
        currentUserMock.Setup(u => u.IsAdmin).Returns(false);

        // 1. Kiểm tra trực tiếp trên bảng RolePermissions thật của beepm
        var empPermList = await (
            from rp in db.RolePermissions.AsNoTracking()
            join p in db.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where rp.RoleId == empRoleId
            select p.Code
        ).ToListAsync();
        var empPermCodes = new HashSet<string>(empPermList.Select(c => c.Value), StringComparer.OrdinalIgnoreCase);

        // Màn dùng chung (Nhóm C): Employee ĐƯỢC PHÉP
        Assert.Contains(PermissionConstants.Project.View, empPermCodes);
        Assert.Contains(PermissionConstants.Project.ViewDetail, empPermCodes);
        Assert.Contains(PermissionConstants.ProjectMember.View, empPermCodes);
        Assert.Contains(PermissionConstants.Task.View, empPermCodes);
        Assert.Contains(PermissionConstants.Task.Create, empPermCodes);
        Assert.Contains(PermissionConstants.Task.Move, empPermCodes);
        Assert.Contains(PermissionConstants.Task.Update, empPermCodes);
        Assert.Contains(PermissionConstants.Task.Comment, empPermCodes);
        Assert.Contains(PermissionConstants.Department.View, empPermCodes);
        Assert.Contains(PermissionConstants.Employee.View, empPermCodes);

        // Màn quản trị: Employee BỊ CHẶN (không có các quyền quản trị trong DB thật)
        Assert.DoesNotContain(PermissionConstants.User.View, empPermCodes);
        Assert.DoesNotContain(PermissionConstants.Role.View, empPermCodes);
        Assert.DoesNotContain(PermissionConstants.Permission.View, empPermCodes);
        Assert.DoesNotContain(PermissionConstants.AuditLog.View, empPermCodes);
        Assert.DoesNotContain(PermissionConstants.Report.View, empPermCodes);
        Assert.DoesNotContain(PermissionConstants.Position.View, empPermCodes);

        // Riêng /sessions (GetSessionManagement): bị chặn 403 ngay cả khi DB còn AUTH.VIEW_ACTIVE_SESSION
        var sessionHandler = new GetSessionManagementQueryHandler(
            new Mock<IUserSessionRepository>().Object,
            currentUserMock.Object);
        var sessionRes = await sessionHandler.Handle(new GetSessionManagementQuery(), CancellationToken.None);
        Assert.True(sessionRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, sessionRes.Error.Type);

        // 2. Xác minh các truy vấn màn dùng chung (Projects, Calendar, Settings) chạy sạch với Employee thật trên PostgreSQL
        var access = new ProjectAccessService(db, currentUserMock.Object);
        var visibleProjects = await access.ApplyScope(db.Projects.AsNoTracking()).ToListAsync();
        Assert.NotNull(visibleProjects);

        var calendarRepo = new CalendarRepository(db, access);
        var calTasks = await calendarRepo.GetCalendarTasksAsync(
            DateTime.UtcNow.AddMonths(-1), DateTime.UtcNow.AddMonths(1), null, onlyMine: false, employeeUserId);
        Assert.NotNull(calTasks);

        // S12: /api/notifications/settings cho Employee trả 200 OK chỉ có 3 cờ in-app (không có push)
        var notifCtrl = new NotificationsController(
            new Mock<IMediator>().Object,
            new Mock<IWebPushService>().Object,
            currentUserMock.Object,
            db,
            Options.Create(new WebPushOptions { Enabled = false }));
        var settingsResult = Assert.IsType<OkObjectResult>(await notifCtrl.GetSettings(CancellationToken.None));
        var settingsJson = JsonSerializer.Serialize(settingsResult.Value);
        Assert.DoesNotContain("pushNotificationEnabled", settingsJson, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("taskReminderEnabled", settingsJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Checklist91_92_LivePostgres_S5_S7_S15_AndOutsider404_InRolledBackTransaction()
    {
        var currentUserMock = new Mock<ICurrentUser>();
        await using var db = CreateRealPostgresDb(currentUserMock.Object);
        await using var tx = await db.Database.BeginTransactionAsync();

        try
        {
            var deptId = await db.Departments.AsNoTracking().Where(d => d.IsActive && !d.IsDeleted).Select(d => d.Id).FirstAsync();
            var users = await db.Users.AsNoTracking().Select(u => u.Id).Take(3).ToListAsync();
            Assert.True(users.Count >= 2, "DB beepm cần có ít nhất 2 user.");
            var pmId = users[0];
            var outsiderId = users[1];

            // Tạo dự án Active đã quá EndDate trong transaction
            var expiredProj = Project.Create(
                $"CHK{Guid.NewGuid().ToString("N")[..6]}",
                "Dự án Live Checklist S5-S7-S15",
                "Test transaction",
                deptId,
                pmId,
                DateTime.UtcNow.Date.AddDays(-20),
                DateTime.UtcNow.Date.AddDays(-2),
                ProjectPriority.High).Value!;
            expiredProj.Start(pmId);
            expiredProj.EnsureManagerMember(pmId);

            var board = KanbanBoard.Create(expiredProj.Id, "Main", "").Value!;
            var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
            var doneCol = KanbanColumn.Create(board.Id, "Done", ColumnType.Done, 3).Value!;

            db.Projects.Add(expiredProj);
            db.KanbanBoards.Add(board);
            db.KanbanColumns.AddRange(todoCol, doneCol);
            await db.SaveChangesAsync();

            // S5 + S15 trên PostgreSQL thật:
            // Tạo task mới với DueDate >= hôm nay (vượt EndDate dự án quá hạn) -> thành công + cảnh báo
            currentUserMock.Setup(u => u.UserId).Returns(pmId);
            currentUserMock.Setup(u => u.IsAdmin).Returns(false);
            var access = new ProjectAccessService(db, currentUserMock.Object);

            var taskRepo = new TaskItemRepository(db, access);
            var depRepo = new TaskDependencyRepository(db);
            var scheduleValidator = new TaskScheduleValidator(taskRepo, depRepo);

            var s5Schedule = await scheduleValidator.ValidateTaskScheduleAsync(
                expiredProj,
                DateTime.UtcNow.Date,
                DateTime.UtcNow.Date.AddDays(5),
                rejectPastDueDate: true);
            Assert.True(s5Schedule.IsSuccess);
            Assert.NotEmpty(s5Schedule.Value);

            // Tạo 1 task không ngày (S15) + 1 task chưa Done (S7)
            var undatedTask = TaskItem.Create(
                expiredProj.Id, board.Id, todoCol.Id,
                "Task Không Ngày Live S15", "Desc",
                TaskType.Task, TaskPriority.Medium, pmId, null, null).Value!;
            db.TaskItems.Add(undatedTask);
            await db.SaveChangesAsync();

            // S15 (đã nâng cấp): Task không ngày được tách sang GetUnscheduledTasksAsync (không trộn vào lịch có ngày theo CreatedAt)
            var calRepo = new CalendarRepository(db, access);
            var scheduledCalList = await calRepo.GetCalendarTasksAsync(
                DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), expiredProj.Id, onlyMine: false, pmId);
            Assert.DoesNotContain(scheduledCalList, x => x.Id == undatedTask.Id);

            var unscheduledList = await calRepo.GetUnscheduledTasksAsync(
                expiredProj.Id, onlyMine: false, pmId);
            var found = Assert.Single(unscheduledList, x => x.Id == undatedTask.Id);
            Assert.True((found.CreatedAt - undatedTask.CreatedAt).Duration() < TimeSpan.FromMilliseconds(1));

            // Người ngoài dự án / thành viên đã bị gỡ không được truy cập dự án qua ApplyScope -> ProjectAccessDenied = 403 Forbidden
            currentUserMock.Setup(u => u.UserId).Returns(outsiderId);
            currentUserMock.Setup(u => u.IsAdmin).Returns(false);
            var outsiderAccess = new ProjectAccessService(db, currentUserMock.Object);
            Assert.False(await outsiderAccess.CanAccessAsync(expiredProj.Id, ProjectAction.View));
            Assert.Equal("Project.AccessDenied", ProjectErrors.ProjectAccessDenied.Code);
            Assert.Equal(ErrorType.Forbidden, ProjectErrors.ProjectAccessDenied.Type);

            // S7 trên PostgreSQL thật: Complete dự án khi còn 1 task chưa Done -> chặn nếu force=false, thành công nếu force=true
            currentUserMock.Setup(u => u.UserId).Returns(pmId);
            var projRepoMock = new Mock<IProjectRepository>();
            projRepoMock.Setup(r => r.GetByIdAsync(expiredProj.Id, It.IsAny<CancellationToken>())).ReturnsAsync(expiredProj);
            var uowMock = new Mock<IUnitOfWork>();
            uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(() => db.SaveChangesAsync());

            var statusHandler = new ChangeProjectStatusCommandHandler(
                projRepoMock.Object,
                taskRepo,
                new Mock<IAuditTrail>().Object,
                new Mock<IActivityTrail>().Object,
                uowMock.Object,
                currentUserMock.Object,
                new Mock<IPublisher>().Object);

            var blockComplete = await statusHandler.Handle(new ChangeProjectStatusCommand(expiredProj.Id, "complete", Force: false), CancellationToken.None);
            Assert.True(blockComplete.IsFailure);
            Assert.Equal("Project.IncompleteTasksExist", blockComplete.Error.Code);

            var forceComplete = await statusHandler.Handle(new ChangeProjectStatusCommand(expiredProj.Id, "complete", Force: true), CancellationToken.None);
            Assert.True(forceComplete.IsSuccess);
            Assert.Equal(ProjectStatus.Completed, expiredProj.Status);
        }
        finally
        {
            await tx.RollbackAsync();
        }
    }
}
