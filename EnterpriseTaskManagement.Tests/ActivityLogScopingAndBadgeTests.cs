using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Kiểm thử phân quyền dữ liệu (scoping) và đếm hoạt động mới (unread-count) của ActivityLogRepository
/// trực tiếp trên PostgreSQL thật (beepm) trong transaction ROLLBACK.
/// </summary>
public sealed class ActivityLogScopingAndBadgeTests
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
    public async Task ActivityLog_LivePostgres_OnlyAdminSeesAll_NonAdminSeesOwnScope_AndUnreadCountExcludesSelf()
    {
        var currentUserMock = new Mock<ICurrentUser>();
        await using var db = CreateRealPostgresDb(currentUserMock.Object);

        var activeEmployees = await db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive && e.UserId != Guid.Empty)
            .OrderBy(e => e.Id)
            .Take(4)
            .ToListAsync();

        var departments = await db.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Id)
            .Take(2)
            .ToListAsync();

        Assert.True(activeEmployees.Count >= 4, "Cần ít nhất 4 EmployeeProfile đang hoạt động trong DB beepm.");
        Assert.True(departments.Count >= 1, "Cần ít nhất 1 Department đang hoạt động trong DB beepm.");

        // Chọn 4 nhân viên khác nhau không phải trưởng phòng của phòng ban đích (nếu có thể)
        var deptA = departments[0];
        var deptB = departments.Count > 1 ? departments[1] : departments[0];

        var nonDeptManagers = await db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.IsActive &&
                        e.UserId != Guid.Empty &&
                        e.UserId != deptA.ManagerUserId &&
                        e.Id != deptA.ManagerUserId &&
                        e.UserId != deptB.ManagerUserId &&
                        e.Id != deptB.ManagerUserId)
            .OrderBy(e => e.Id)
            .Take(4)
            .ToListAsync();

        Assert.True(nonDeptManagers.Count >= 4, "Cần ít nhất 4 nhân viên không phải trưởng phòng để test scoping.");

        var pmEmp = nonDeptManagers[0];
        var emp1 = nonDeptManagers[1];
        var emp2 = nonDeptManagers[2];
        var otherEmp = nonDeptManagers[3];

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var marker = $"ACT_SCOPE_{Guid.NewGuid():N}";
            var beforeSeedUtc = DateTime.UtcNow.AddSeconds(-1);

            // Tạo Project A (PM = pmEmp, Members = emp1, emp2)
            var projA = Project.Create(
                code: $"PA{Guid.NewGuid():N}"[..12],
                name: $"Project A {marker}",
                description: "Test scope A",
                departmentId: deptA.Id,
                managerId: pmEmp.UserId,
                startDate: DateTime.UtcNow.Date.AddDays(-5),
                endDate: DateTime.UtcNow.Date.AddDays(30),
                priority: ProjectPriority.Medium).Value;
            projA.Start(pmEmp.UserId);

            // Tạo Project B (PM = otherEmp, không có pmEmp, emp1, emp2)
            var projB = Project.Create(
                code: $"PB{Guid.NewGuid():N}"[..12],
                name: $"Project B {marker}",
                description: "Test scope B",
                departmentId: deptB.Id,
                managerId: otherEmp.UserId,
                startDate: DateTime.UtcNow.Date.AddDays(-5),
                endDate: DateTime.UtcNow.Date.AddDays(30),
                priority: ProjectPriority.Medium).Value;
            projB.Start(otherEmp.UserId);

            db.Projects.AddRange(projA, projB);
            await db.SaveChangesAsync();

            db.ProjectMembers.AddRange(
                ProjectMember.Create(projA.Id, emp1.UserId, ProjectMemberRole.Developer).Value,
                ProjectMember.Create(projA.Id, emp2.UserId, ProjectMemberRole.Developer).Value);

            var boardA = KanbanBoard.Create(projA.Id, "Board A", "").Value;
            var boardB = KanbanBoard.Create(projB.Id, "Board B", "").Value;
            db.KanbanBoards.AddRange(boardA, boardB);
            await db.SaveChangesAsync();

            var colA = KanbanColumn.Create(boardA.Id, "Todo", ColumnType.Todo, 0).Value;
            var colB = KanbanColumn.Create(boardB.Id, "Todo", ColumnType.Todo, 0).Value;
            db.KanbanColumns.AddRange(colA, colB);
            await db.SaveChangesAsync();

            // Task A1 (thuộc Project A, giao cho emp1)
            var taskA1 = TaskItem.Create(
                projA.Id, boardA.Id, colA.Id,
                $"Task A1 {marker}", "", TaskType.Task, TaskPriority.Medium,
                pmEmp.UserId, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(5)).Value;
            taskA1.AddAssignee(emp1.Id, pmEmp.UserId);

            // Task A2 (thuộc Project A, CHỈ giao cho emp2, emp1 KHÔNG liên quan)
            var taskA2 = TaskItem.Create(
                projA.Id, boardA.Id, colA.Id,
                $"Task A2 {marker}", "", TaskType.Task, TaskPriority.Medium,
                pmEmp.UserId, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(5)).Value;
            taskA2.AddAssignee(emp2.Id, pmEmp.UserId);

            // Task B1 (thuộc Project B, giao cho otherEmp)
            var taskB1 = TaskItem.Create(
                projB.Id, boardB.Id, colB.Id,
                $"Task B1 {marker}", "", TaskType.Task, TaskPriority.Medium,
                otherEmp.UserId, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(5)).Value;
            taskB1.AddAssignee(otherEmp.Id, otherEmp.UserId);

            db.TaskItems.AddRange(taskA1, taskA2, taskB1);
            await db.SaveChangesAsync();

            // 5 ActivityLogs tương ứng
            var logProjA = ActivityLog.Create(pmEmp.UserId, pmEmp.Id, ActivityType.ProjectUpdated, projA.Id, $"ProjA {marker}", "Cập nhật dự án A").Value;
            var logTaskA1ByPm = ActivityLog.Create(pmEmp.UserId, pmEmp.Id, ActivityType.ChecklistChanged, taskA1.Id, $"TaskA1 PM {marker}", "Cập nhật checklist A1").Value;
            var logTaskA1ByEmp1 = ActivityLog.Create(emp1.UserId, emp1.Id, ActivityType.TaskUpdated, taskA1.Id, $"TaskA1 Emp1 {marker}", "Emp1 tự sửa A1").Value;
            var logTaskA2ByEmp2 = ActivityLog.Create(emp2.UserId, emp2.Id, ActivityType.LabelChanged, taskA2.Id, $"TaskA2 Emp2 {marker}", "Gắn nhãn A2").Value;
            var logTaskB1ByOther = ActivityLog.Create(otherEmp.UserId, otherEmp.Id, ActivityType.AttachmentAdded, taskB1.Id, $"TaskB1 Other {marker}", "Đính kèm tệp B1").Value;

            db.ActivityLogs.AddRange(logProjA, logTaskA1ByPm, logTaskA1ByEmp1, logTaskA2ByEmp2, logTaskB1ByOther);
            await db.SaveChangesAsync();

            var afterSeedUtc = DateTime.UtcNow.AddSeconds(1);
            var projectAccess = new ProjectAccessService(db, currentUserMock.Object);
            var repo = new ActivityLogRepository(db, projectAccess, currentUserMock.Object);

            // 1. ADMIN: thấy TẤT CẢ 5 hoạt động và unread-count = 5 (do adminUserId khác 4 actor)
            var adminUserId = Guid.NewGuid();
            SetCurrentUser(currentUserMock, adminUserId, null, isAdmin: true, roles: new[] { "SUPER_ADMIN" });

            var adminPage = await repo.GetPagedAsync(1, 50, marker, null, null, null, null, "CreatedAt", "desc");
            Assert.Equal(5, adminPage.TotalCount);

            var adminUnread = await repo.GetUnreadCountAsync(beforeSeedUtc);
            Assert.True(adminUnread.Count >= 5, $"Admin phải thấy >= 5 hoạt động mới, thực tế {adminUnread.Count}.");

            var adminFilters = await repo.GetFilterOptionsAsync();
            Assert.Contains(adminFilters.Employees, e => e.Id == otherEmp.Id);

            // 2. EMPLOYEE emp1: chỉ thấy ProjA + TaskA1 (by PM) + TaskA1 (by self) = 3 mục;
            //    KHÔNG thấy TaskA2 (task của emp2) và KHÔNG thấy TaskB1 (dự án B)
            SetCurrentUser(currentUserMock, emp1.UserId, emp1.Id, isAdmin: false, roles: new[] { "EMPLOYEE" });

            var emp1Page = await repo.GetPagedAsync(1, 50, marker, null, null, null, null, "CreatedAt", "desc");
            var emp1Ids = emp1Page.Items.Select(x => x.Id).ToHashSet();
            Assert.Equal(3, emp1Page.TotalCount);
            Assert.Contains(logProjA.Id, emp1Ids);
            Assert.Contains(logTaskA1ByPm.Id, emp1Ids);
            Assert.Contains(logTaskA1ByEmp1.Id, emp1Ids);
            Assert.DoesNotContain(logTaskA2ByEmp2.Id, emp1Ids);
            Assert.DoesNotContain(logTaskB1ByOther.Id, emp1Ids);

            // Unread-count cho emp1: loại trừ hành động tự làm (logTaskA1ByEmp1), nên chỉ còn 2 (logProjA + logTaskA1ByPm)
            var emp1Unread = await repo.GetUnreadCountAsync(beforeSeedUtc);
            Assert.Equal(2, emp1Unread.Count);

            // Sau mốc afterSeedUtc -> unread-count = 0
            var emp1UnreadAfter = await repo.GetUnreadCountAsync(afterSeedUtc);
            Assert.Equal(0, emp1UnreadAfter.Count);

            // Stats cho emp1 cũng phải bị scope trong khoảng [beforeSeedUtc, afterSeedUtc]
            var emp1Stats = await repo.GetStatsAsync(beforeSeedUtc, afterSeedUtc);
            Assert.Equal(3, emp1Stats.Total);

            // Filters cho emp1 chỉ chứa đúng các nhân viên xuất hiện trong phạm vi hoạt động của emp1 (nhỏ hơn danh sách toàn công ty của Admin)
            var emp1Filters = await repo.GetFilterOptionsAsync();
            var emp1AllScoped = await repo.GetPagedAsync(1, 100, null, null, null, null, null, "CreatedAt", "desc");
            var allowedEmpIds = emp1AllScoped.Items
                .Where(x => x.EmployeeId.HasValue)
                .Select(x => x.EmployeeId!.Value)
                .ToHashSet();
            Assert.All(emp1Filters.Employees, e => Assert.Contains(e.Id, allowedEmpIds));
            Assert.True(
                emp1Filters.Employees.Count < adminFilters.Employees.Count,
                $"Bộ lọc nhân viên của employee ({emp1Filters.Employees.Count}) phải hẹp hơn Admin ({adminFilters.Employees.Count}).");

            // 3. PM pmEmp: quản lý Project A -> thấy tất cả 4 hoạt động của Project A, KHÔNG thấy Project B
            SetCurrentUser(currentUserMock, pmEmp.UserId, pmEmp.Id, isAdmin: false, roles: new[] { "EMPLOYEE" });

            var pmPage = await repo.GetPagedAsync(1, 50, marker, null, null, null, null, "CreatedAt", "desc");
            var pmIds = pmPage.Items.Select(x => x.Id).ToHashSet();
            Assert.Equal(4, pmPage.TotalCount);
            Assert.Contains(logProjA.Id, pmIds);
            Assert.Contains(logTaskA1ByPm.Id, pmIds);
            Assert.Contains(logTaskA1ByEmp1.Id, pmIds);
            Assert.Contains(logTaskA2ByEmp2.Id, pmIds);
            Assert.DoesNotContain(logTaskB1ByOther.Id, pmIds);

            // Unread-count cho PM: trừ 2 hành động tự làm (logProjA, logTaskA1ByPm) -> còn 2 (emp1, emp2)
            var pmUnread = await repo.GetUnreadCountAsync(beforeSeedUtc);
            Assert.Equal(2, pmUnread.Count);

            // 4. Role không phải Admin (ví dụ Auditor) không còn được xem toàn bộ hệ thống
            var auditorUserId = Guid.NewGuid();
            SetCurrentUser(currentUserMock, auditorUserId, null, isAdmin: false, roles: new[] { "Auditor" });
            var auditorPage = await repo.GetPagedAsync(1, 50, marker, null, null, null, null, "CreatedAt", "desc");
            Assert.Equal(0, auditorPage.TotalCount);
        }
        finally
        {
            await tx.RollbackAsync();
        }
    }

    private static void SetCurrentUser(
        Mock<ICurrentUser> mock,
        Guid userId,
        Guid? employeeId,
        bool isAdmin,
        string[] roles)
    {
        mock.SetupGet(x => x.UserId).Returns(userId);
        mock.SetupGet(x => x.EmployeeId).Returns(employeeId);
        mock.SetupGet(x => x.IsAdmin).Returns(isAdmin);
        mock.SetupGet(x => x.Roles).Returns(roles);
    }
}
