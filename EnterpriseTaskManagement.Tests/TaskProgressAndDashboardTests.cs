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
        Assert.Equal(100, parent.Progress);

        child.ChangeStatus(TaskStatusEnum.InProgress);
        await repository.RecalculateTaskProgressAsync(child.Id);

        Assert.Equal(50, child.Progress);
        Assert.Equal(50, parent.Progress);
        Assert.Equal(TaskStatusEnum.InProgress, parent.Status);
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
