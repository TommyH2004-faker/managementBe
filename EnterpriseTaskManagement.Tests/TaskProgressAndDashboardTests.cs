using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class TaskProgressAndDashboardTests
{
    [Fact]
    public async Task DoneTaskWithoutChecklist_RemainsAtOneHundredAfterRecalculation()
    {
        await using var db = CreateDbContext();
        var actorId = Guid.NewGuid();
        var task = CreateTask(actorId, "Done without checklist");
        task.UpdateProgress(40);
        task.ChangeStatus(TaskStatusEnum.Done);
        db.TaskItems.Add(task);
        await db.SaveChangesAsync();

        var repository = new ChecklistRepository(db);
        await repository.RecalculateTaskProgressAsync(task.Id);

        Assert.Equal(100, task.Progress);
    }

    [Fact]
    public async Task ReopeningChild_RecalculatesChecklistProgressAndRollsUpToParent()
    {
        await using var db = CreateDbContext();
        var actorId = Guid.NewGuid();
        var parent = CreateTask(actorId, "Parent");
        parent.ChangeStatus(TaskStatusEnum.InProgress);
        var child = CreateTask(actorId, "Child");
        child.SetParent(parent.Id);
        child.ChangeStatus(TaskStatusEnum.Done);

        var checklist = Checklist.Create(child.Id, "Checklist").Value!;
        var completedItem = ChecklistItem.Create(checklist.Id, "Completed", 0).Value!;
        completedItem.Complete();
        var pendingItem = ChecklistItem.Create(checklist.Id, "Pending", 1).Value!;

        db.TaskItems.AddRange(parent, child);
        db.Checklists.Add(checklist);
        db.ChecklistItems.AddRange(completedItem, pendingItem);
        await db.SaveChangesAsync();

        var repository = new ChecklistRepository(db);
        await repository.RecalculateTaskProgressAsync(child.Id);
        Assert.Equal(100, child.Progress);
        // B: Task cha chưa Done bị chặn trần tối đa 95% dù toàn bộ con đã Done
        Assert.Equal(95, parent.Progress);

        child.ChangeStatus(TaskStatusEnum.InProgress);
        await repository.RecalculateTaskProgressAsync(child.Id);

        Assert.Equal(50, child.Progress);
        Assert.Equal(50, parent.Progress);
        Assert.Equal(TaskStatusEnum.InProgress, parent.Status);
    }

    [Fact]
    public async Task NonDoneTaskCapsAt95_AndProjectCapsAt99UntilAllTasksDone()
    {
        await using var db = CreateDbContext();
        var managerId = Guid.NewGuid();
        var project = CreateProject(managerId, "CAP95");
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;

        var leafInProg = TaskItem.Create(project.Id, board.Id, Guid.NewGuid(), "Leaf InProgress", "", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
        leafInProg.ChangeStatus(TaskStatusEnum.InProgress);
        var checklist = Checklist.Create(leafInProg.Id, "CL").Value!;
        var item1 = ChecklistItem.Create(checklist.Id, "I1", 0).Value!;
        var item2 = ChecklistItem.Create(checklist.Id, "I2", 1).Value!;
        item1.Complete();
        item2.Complete();

        var doneTask = TaskItem.Create(project.Id, board.Id, Guid.NewGuid(), "Done Task", "", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
        doneTask.ChangeStatus(TaskStatusEnum.Done);

        db.Projects.Add(project);
        db.KanbanBoards.Add(board);
        db.TaskItems.AddRange(leafInProg, doneTask);
        db.Checklists.Add(checklist);
        db.ChecklistItems.AddRange(item1, item2);
        await db.SaveChangesAsync();

        var checklistRepo = new ChecklistRepository(db);
        await checklistRepo.RecalculateTaskProgressAsync(leafInProg.Id);
        await db.SaveChangesAsync();

        // Leaf chưa Done tick 100% checklist -> tối đa 95%
        Assert.Equal(95, leafInProg.Progress);

        // Dự án còn 1 task chưa Done -> OverallProgress tối đa 99% (kể cả khi nhiều task Done kéo trung bình lên 99.x%)
        var access = new Mock<IProjectAccessService>();
        access.Setup(s => s.ApplyScope(It.IsAny<IQueryable<Project>>())).Returns((IQueryable<Project> q) => q);
        var currentUser = new Mock<EnterpriseTaskManagement.Application.Abstractions.Authentication.ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(true);
        var projectRepo = new ProjectRepository(db, access.Object, currentUser.Object);

        for (var i = 0; i < 20; i++)
        {
            var extraDone = TaskItem.Create(project.Id, board.Id, Guid.NewGuid(), $"Done {i}", "", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
            extraDone.ChangeStatus(TaskStatusEnum.Done);
            db.TaskItems.Add(extraDone);
        }
        await db.SaveChangesAsync();

        var progressBeforeAllDone = await projectRepo.GetProgressAsync(project.Id);
        Assert.NotNull(progressBeforeAllDone);
        Assert.Equal(99, progressBeforeAllDone!.OverallProgress);

        // Khi task cuối cùng chuyển sang Done -> dự án tròn 100%
        leafInProg.ChangeStatus(TaskStatusEnum.Done);
        await checklistRepo.RecalculateTaskProgressAsync(leafInProg.Id);
        await db.SaveChangesAsync();
        Assert.Equal(100, leafInProg.Progress);

        var progressAllDone = await projectRepo.GetProgressAsync(project.Id);
        Assert.NotNull(progressAllDone);
        Assert.Equal(100, progressAllDone!.OverallProgress);
        Assert.Equal(0, progressAllDone.IncompleteTaskCount);
        Assert.False(progressAllDone.HasIncompleteTasks);
    }

    [Fact]
    public async Task ParentTaskNotDone_WhenAllChildrenDone_CapsProjectAt99_AcrossProgressPagedAndReport()
    {
        await using var db = CreateDbContext();
        var managerId = Guid.NewGuid();
        var project = CreateProject(managerId, "PARENT99");
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;

        var parent = TaskItem.Create(project.Id, board.Id, Guid.NewGuid(), "Parent Not Done", "", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
        parent.ChangeStatus(TaskStatusEnum.InProgress);

        var child1 = TaskItem.Create(project.Id, board.Id, Guid.NewGuid(), "Child 1 Done", "", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
        child1.SetParent(parent.Id);
        child1.ChangeStatus(TaskStatusEnum.Done);

        var child2 = TaskItem.Create(project.Id, board.Id, Guid.NewGuid(), "Child 2 Done", "", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
        child2.SetParent(parent.Id);
        child2.ChangeStatus(TaskStatusEnum.Done);

        db.Projects.Add(project);
        db.KanbanBoards.Add(board);
        db.TaskItems.AddRange(parent, child1, child2);
        await db.SaveChangesAsync();

        var access = new Mock<IProjectAccessService>();
        access.Setup(s => s.ApplyScope(It.IsAny<IQueryable<Project>>())).Returns((IQueryable<Project> q) => q);
        var currentUser = new Mock<EnterpriseTaskManagement.Application.Abstractions.Authentication.ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(true);

        var projectRepo = new ProjectRepository(db, access.Object, currentUser.Object);

        // 1. Chi tiết tiến độ dự án (và điều kiện banner Kanban/ProjectDetail): tối đa 99%, IncompleteTaskCount = 1 -> KHÔNG hiện banner
        var detailProgress = await projectRepo.GetProgressAsync(project.Id);
        Assert.NotNull(detailProgress);
        Assert.Equal(99, detailProgress!.OverallProgress);
        Assert.Equal(1, detailProgress.IncompleteTaskCount);
        Assert.True(detailProgress.HasIncompleteTasks);

        // 2. Danh sách dự án (GetPageAsync): tối đa 99%
        var page = await projectRepo.GetPageAsync(new EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList.ProjectListQuery { Page = 1, PageSize = 10 });
        var summary = Assert.Single(page.Items, p => p.Id == project.Id);
        Assert.Equal(99, summary.Progress);

        // 3. Báo cáo tiến độ dự án (ReportRepository): không bao giờ 100% khi task cha chưa Done
        var reportRepo = new ReportRepository(db, access.Object, currentUser.Object);
        var reportItems = await reportRepo.GetProjectProgressReportAsync(new EnterpriseTaskManagement.Application.DTOs.ReportFilterInput());
        var reportProj = Assert.Single(reportItems, r => r.ProjectId == project.Id);
        Assert.True(reportProj.Progress <= 99);

        // 4. Khi task cha chuyển sang Done -> đồng bộ đạt tròn 100% và IncompleteTaskCount = 0
        parent.ChangeStatus(TaskStatusEnum.Done);
        await db.SaveChangesAsync();

        var finalProgress = await projectRepo.GetProgressAsync(project.Id);
        Assert.Equal(100, finalProgress!.OverallProgress);
        Assert.Equal(0, finalProgress.IncompleteTaskCount);
        Assert.False(finalProgress.HasIncompleteTasks);

        var finalPage = await projectRepo.GetPageAsync(new EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList.ProjectListQuery { Page = 1, PageSize = 10 });
        Assert.Equal(100, Assert.Single(finalPage.Items, p => p.Id == project.Id).Progress);

        var finalReport = await reportRepo.GetProjectProgressReportAsync(new EnterpriseTaskManagement.Application.DTOs.ReportFilterInput());
        Assert.Equal(100, Assert.Single(finalReport, r => r.ProjectId == project.Id).Progress);
    }

    [Fact]
    public async Task DashboardWithoutDateRangeIncludesOldTasksButExcludesDeletedProjects()
    {
        await using var db = CreateDbContext();
        var managerId = Guid.NewGuid();
        var activeProject = CreateProject(managerId, "ACTIVE");
        var deletedProject = CreateProject(managerId, "DELETED");
        deletedProject.SoftDelete(managerId);

        var oldInProgressTask = CreateTask(managerId, "Old in progress", activeProject.Id);
        oldInProgressTask.ChangeStatus(TaskStatusEnum.InProgress);
        var oldRecentlyCompletedTask = CreateTask(managerId, "Old but recently completed", activeProject.Id);
        oldRecentlyCompletedTask.ChangeStatus(TaskStatusEnum.Done);
        var deletedProjectTask = CreateTask(managerId, "Deleted project task", deletedProject.Id);

        db.Projects.AddRange(activeProject, deletedProject);
        db.TaskItems.AddRange(oldInProgressTask, oldRecentlyCompletedTask, deletedProjectTask);
        db.Entry(oldInProgressTask).Property(task => task.CreatedAt).CurrentValue = DateTime.UtcNow.AddDays(-40);
        db.Entry(oldRecentlyCompletedTask).Property(task => task.CreatedAt).CurrentValue = DateTime.UtcNow.AddDays(-40);
        db.Entry(deletedProjectTask).Property(task => task.CreatedAt).CurrentValue = DateTime.UtcNow.AddDays(-40);
        await db.SaveChangesAsync();

        var access = new Mock<IProjectAccessService>();
        access.Setup(service => service.ApplyScope(It.IsAny<IQueryable<Project>>()))
            .Returns((IQueryable<Project> projects) => projects);
        var repository = new DashboardRepository(db, access.Object);

        var allTasksSummary = await repository.GetSummaryAsync();
        Assert.Equal(1, allTasksSummary.TotalProjects);
        Assert.Equal(2, allTasksSummary.TotalTasks);
        Assert.Equal(1, allTasksSummary.CompletedTasks);
        Assert.Equal(1, allTasksSummary.TasksCompletedLast28Days);

        var explicitRangeSummary = await repository.GetSummaryAsync(
            fromDate: DateTime.UtcNow.Date.AddDays(-1),
            toDate: DateTime.UtcNow.Date);
        Assert.Equal(0, explicitRangeSummary.TotalTasks);
        Assert.Equal(1, explicitRangeSummary.TasksCompletedLast28Days);
    }

    [Fact]
    public async Task WeeklyDashboardReturnsOnlyCreatedAndCompletedCounts()
    {
        await using var db = CreateDbContext();
        var managerId = Guid.NewGuid();
        var project = CreateProject(managerId, "WEEKLY");
        var inProgressTask = CreateTask(managerId, "In progress", project.Id);
        inProgressTask.ChangeStatus(TaskStatusEnum.InProgress);
        var doneTask = CreateTask(managerId, "Done", project.Id);
        doneTask.ChangeStatus(TaskStatusEnum.Done);
        db.Projects.Add(project);
        db.TaskItems.AddRange(inProgressTask, doneTask);
        await db.SaveChangesAsync();

        var access = new Mock<IProjectAccessService>();
        access.Setup(service => service.ApplyScope(It.IsAny<IQueryable<Project>>()))
            .Returns((IQueryable<Project> projects) => projects);
        var repository = new DashboardRepository(db, access.Object);

        var trend = await repository.GetWeeklyTrendAsync(numberOfWeeks: 1);
        var json = JsonSerializer.Serialize(trend, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal(2, trend.TotalTasksCreated);
        Assert.Equal(1, trend.TotalTasksCompleted);
        Assert.DoesNotContain("tasksInProgress", json, StringComparison.Ordinal);
        Assert.DoesNotContain("completionRate", json, StringComparison.Ordinal);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_task_progress_dashboard_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<EnterpriseTaskManagement.Application.Abstractions.Authentication.ICurrentUser>().Object);
    }

    private static Project CreateProject(Guid managerId, string code)
    {
        var project = Project.Create(
            code,
            code,
            "",
            Guid.NewGuid(),
            managerId,
            DateTime.UtcNow.Date.AddDays(-20),
            DateTime.UtcNow.Date.AddDays(20),
            ProjectPriority.Medium).Value!;
        project.Start();
        return project;
    }

    private static TaskItem CreateTask(Guid actorId, string title, Guid? projectId = null)
    {
        return TaskItem.Create(
            projectId ?? Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            title,
            "",
            TaskType.Task,
            TaskPriority.Medium,
            actorId,
            null,
            null).Value!;
    }
}
