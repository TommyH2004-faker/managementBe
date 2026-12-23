using EnterpriseTaskManagement.Domain.Common;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using Xunit;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Kiểm thử quy tắc quá hạn thống nhất theo múi giờ Việt Nam (UTC+7, date-only):
/// - Chỉ tính quá hạn từ NGÀY HÔM SAU của hạn (DueDate &lt; ngày hiện tại theo giờ VN).
/// - Đúng ngày hạn (kể cả 00:01, 12:00, 23:59 giờ VN) KHÔNG bị tính quá hạn.
/// - Khung 0h–7h sáng giờ VN (17:00–23:59 UTC ngày hôm trước) PHẢI chuyển sang ngày mới theo giờ VN.
/// - Công việc đã Done (hoặc Dự án đã Completed/Cancelled/OnHold) KHÔNG bao giờ quá hạn.
/// </summary>
public sealed class VietnamOverdueRulesTests
{
    [Fact]
    public void TaskDueToday_ShouldNotBeOverdue_AtAnyTimeOfDayVietnam()
    {
        var dueDate = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);

        // 2026-12-23 00:05 giờ VN = 2026-12-22 17:05 UTC (khung 0h-7h sáng VN)
        var earlyMorningVn = new DateTime(2026, 12, 22, 17, 5, 0, DateTimeKind.Utc);
        // 2026-12-23 06:59 giờ VN = 2026-12-22 23:59 UTC
        var beforeSevenAmVn = new DateTime(2026, 12, 22, 23, 59, 0, DateTimeKind.Utc);
        // 2026-12-23 14:30 giờ VN = 2026-12-23 07:30 UTC (lỗi cũ báo quá hạn sau 07:00 sáng VN!)
        var afternoonVn = new DateTime(2026, 12, 23, 7, 30, 0, DateTimeKind.Utc);
        // 2026-12-23 23:59 giờ VN = 2026-12-23 16:59 UTC
        var endOfDayVn = new DateTime(2026, 12, 23, 16, 59, 59, DateTimeKind.Utc);

        foreach (var utcNow in new[] { earlyMorningVn, beforeSevenAmVn, afternoonVn, endOfDayVn })
        {
            Assert.False(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.Todo, utcNow));
            Assert.False(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.InProgress, utcNow));
            Assert.False(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.Review, utcNow));
            Assert.Equal(0, VietnamTime.GetTaskOverdueDays(dueDate, DomainTaskStatus.InProgress, utcNow));
        }
    }

    [Fact]
    public void TaskDueYesterday_ShouldBeOverdue_EvenDuringZeroToSevenAmVietnamWindow()
    {
        var dueDate = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);

        // 2026-12-24 00:01 giờ VN = 2026-12-23 17:01 UTC (DateTime.UtcNow.Date vẫn là 23/12!)
        var justAfterMidnightVn = new DateTime(2026, 12, 23, 17, 1, 0, DateTimeKind.Utc);
        // 2026-12-24 03:30 giờ VN = 2026-12-23 20:30 UTC
        var threeThirtyAmVn = new DateTime(2026, 12, 23, 20, 30, 0, DateTimeKind.Utc);
        // 2026-12-24 06:59 giờ VN = 2026-12-23 23:59 UTC
        var beforeSevenAmVn = new DateTime(2026, 12, 23, 23, 59, 0, DateTimeKind.Utc);
        // 2026-12-24 10:00 giờ VN = 2026-12-24 03:00 UTC
        var midMorningVn = new DateTime(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc);

        foreach (var utcNow in new[] { justAfterMidnightVn, threeThirtyAmVn, beforeSevenAmVn, midMorningVn })
        {
            Assert.Equal(new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc), VietnamTime.GetTodayUtc(utcNow));
            Assert.True(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.Todo, utcNow));
            Assert.True(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.InProgress, utcNow));
            Assert.True(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.Review, utcNow));
            Assert.Equal(1, VietnamTime.GetTaskOverdueDays(dueDate, DomainTaskStatus.InProgress, utcNow));
        }
    }

    [Fact]
    public void TaskDueTomorrow_ShouldNeverBeOverdue()
    {
        var dueDate = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);

        // 2026-12-23 02:00 giờ VN = 2026-12-22 19:00 UTC
        var earlyVn = new DateTime(2026, 12, 22, 19, 0, 0, DateTimeKind.Utc);
        // 2026-12-23 23:59 giờ VN = 2026-12-23 16:59 UTC
        var lateVn = new DateTime(2026, 12, 23, 16, 59, 0, DateTimeKind.Utc);

        Assert.False(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.Todo, earlyVn));
        Assert.False(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.Todo, lateVn));
        Assert.Equal(0, VietnamTime.GetTaskOverdueDays(dueDate, DomainTaskStatus.Todo, lateVn));
    }

    [Fact]
    public void DoneTask_ShouldNeverBeOverdue_EvenWhenDueDateIsInThePast()
    {
        var dueDate = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
        var nowUtc = new DateTime(2026, 12, 24, 3, 0, 0, DateTimeKind.Utc);

        Assert.False(VietnamTime.IsTaskOverdue(dueDate, DomainTaskStatus.Done, nowUtc));
        Assert.Equal(0, VietnamTime.GetTaskOverdueDays(dueDate, DomainTaskStatus.Done, nowUtc));
    }

    [Fact]
    public void ProjectOverdue_ShouldFollowVietnamDateOnlyRule_AndIgnoreCompletedCancelledOnHold()
    {
        var endDate = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);
        // 2026-12-23 23:59 VN => chưa quá hạn
        var sameDayLateVn = new DateTime(2026, 12, 23, 16, 59, 0, DateTimeKind.Utc);
        // 2026-12-24 00:05 VN => quá hạn 1 ngày (dù UTC vẫn 23/12)
        var nextDayZeroAmVn = new DateTime(2026, 12, 23, 17, 5, 0, DateTimeKind.Utc);

        Assert.False(VietnamTime.IsProjectOverdue(endDate, ProjectStatus.Active, sameDayLateVn));
        Assert.True(VietnamTime.IsProjectOverdue(endDate, ProjectStatus.Active, nextDayZeroAmVn));
        Assert.True(VietnamTime.IsProjectOverdue(endDate, ProjectStatus.Planning, nextDayZeroAmVn));
        Assert.Equal(1, VietnamTime.GetProjectOverdueDays(endDate, ProjectStatus.Active, nextDayZeroAmVn));

        Assert.False(VietnamTime.IsProjectOverdue(endDate, ProjectStatus.Completed, nextDayZeroAmVn));
        Assert.False(VietnamTime.IsProjectOverdue(endDate, ProjectStatus.Cancelled, nextDayZeroAmVn));
        Assert.False(VietnamTime.IsProjectOverdue(endDate, ProjectStatus.OnHold, nextDayZeroAmVn));
    }

    [Fact]
    public void ProjectPolicy_AllowedActions_OmitsDelete_ForDepartmentDeputyWhoIsManager()
    {
        var deputyActions = ProjectPolicy.GetAllowedActions(
            ProjectStatus.Active,
            isAdmin: false,
            isManager: true,
            isDepartmentHead: false,
            isDepartmentDeputy: true);

        Assert.DoesNotContain("delete", deputyActions);
        Assert.Contains("edit", deputyActions);
        Assert.Contains("complete", deputyActions);

        var headActions = ProjectPolicy.GetAllowedActions(
            ProjectStatus.Active,
            isAdmin: false,
            isManager: true,
            isDepartmentHead: true,
            isDepartmentDeputy: false);

        Assert.Contains("delete", headActions);
        Assert.Contains("change_manager", headActions);

        var adminActions = ProjectPolicy.GetAllowedActions(
            ProjectStatus.Active,
            isAdmin: true,
            isManager: false,
            isDepartmentHead: false,
            isDepartmentDeputy: true);

        Assert.Contains("delete", adminActions);
    }
}
