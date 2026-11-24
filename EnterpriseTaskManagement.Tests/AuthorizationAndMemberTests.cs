using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class AuthorizationAndMemberTests
{
    private static Project CreateActiveProject(Guid managerId)
    {
        var project = Project.Create("P2", "Dự án B", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start();
        return project;
    }

    [Fact]
    public async Task RemoveProjectMember_WithoutPermission_ReturnsForbidden()
    {
        var managerId = Guid.NewGuid();
        var randomEmployeeId = Guid.NewGuid();
        var targetMemberId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(randomEmployeeId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo.Object, new Mock<ITaskAssignmentRepository>().Object, new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, new Mock<IPublisher>().Object);

        var result = await handler.Handle(new RemoveProjectMemberCommand(project.Id, targetMemberId), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("ProjectMember.RemoveForbidden", result.Error.Code);
    }

    [Fact]
    public async Task RemoveProjectMember_TargetIsManager_ReturnsCannotRemoveManager()
    {
        var managerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(adminId);
        currentUser.Setup(u => u.IsAdmin).Returns(true);

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo.Object, new Mock<ITaskAssignmentRepository>().Object, new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, new Mock<IPublisher>().Object);

        var result = await handler.Handle(new RemoveProjectMemberCommand(project.Id, managerId), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Project.CannotRemoveManager", result.Error.Code);
    }

    [Fact]
    public async Task RemoveProjectMember_WithActiveTasks_UnassignsAndPublishesTaskUnassignedEvent()
    {
        var managerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);
        var member = ProjectMember.Create(project.Id, memberId).Value!;
        var task = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "API Auth", "", TaskType.Task, TaskPriority.High, managerId, null, null).Value!;
        var assignment = TaskAssignment.Create(task.Id, memberId, managerId).Value!;

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        projectRepo.Setup(r => r.GetMemberAsync(project.Id, memberId, It.IsAny<CancellationToken>())).ReturnsAsync(member);

        var assignRepo = new Mock<ITaskAssignmentRepository>();
        assignRepo.Setup(r => r.GetActiveByProjectAndAssigneeAsync(project.Id, memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskAssignment> { assignment });

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var publisher = new Mock<IPublisher>();

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo.Object, assignRepo.Object, taskRepo.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, publisher.Object);

        var result = await handler.Handle(new RemoveProjectMemberCommand(project.Id, memberId), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(member.IsActive);
        Assert.False(assignment.IsActive);

        publisher.Verify(p => p.Publish(It.Is<ProjectMemberRemovedEvent>(e => e.RemovedUserId == memberId), It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.Publish(
            It.Is<TaskUnassignedEvent>(e => e.TaskId == task.Id && e.NotifyOwnersOnly && e.RemovedMemberUserId == memberId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateTask_AssigneeCannotChangeTitleOrDueDate_ReporterCan()
    {
        var managerId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);
        var originalDue = DateTime.UtcNow.AddDays(10).Date;
        var task = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Old Title", "Old Desc", TaskType.Task, TaskPriority.Medium, reporterId, DateTime.UtcNow.Date, originalDue).Value!;
        task.AddAssignee(assigneeId, reporterId);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var schedule = new Mock<ITaskScheduleValidator>();
        schedule.Setup(s => s.ValidateTaskScheduleAsync(project, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), false, task.Id, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // 1. Assignee sửa Title + DueDate -> Forbidden
        var assigneeUser = new Mock<ICurrentUser>();
        assigneeUser.Setup(u => u.UserId).Returns(assigneeId);
        assigneeUser.Setup(u => u.IsAdmin).Returns(false);

        var assigneeHandler = new UpdateTaskCommandHandler(
            taskRepo.Object, projectRepo.Object, access.Object, schedule.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, assigneeUser.Object, new Mock<IPublisher>().Object);

        var assigneeResult = await assigneeHandler.Handle(
            new UpdateTaskCommand(task.Id, "Hacked Title", "Old Desc", TaskPriority.High, task.StartDate, originalDue.AddDays(3)),
            CancellationToken.None);

        Assert.True(assigneeResult.IsFailure);
        Assert.Equal("Task.FieldUpdateForbidden", assigneeResult.Error.Code);
        Assert.Contains("tiêu đề", assigneeResult.Error.Description);
        Assert.Contains("hạn chót", assigneeResult.Error.Description);

        // 2. Reporter sửa Title + DueDate -> OK
        var reporterUser = new Mock<ICurrentUser>();
        reporterUser.Setup(u => u.UserId).Returns(reporterId);
        reporterUser.Setup(u => u.IsAdmin).Returns(false);

        var publisher = new Mock<IPublisher>();
        var reporterHandler = new UpdateTaskCommandHandler(
            taskRepo.Object, projectRepo.Object, access.Object, schedule.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, reporterUser.Object, publisher.Object);

        var reporterResult = await reporterHandler.Handle(
            new UpdateTaskCommand(task.Id, "New Title", "New Desc", TaskPriority.High, task.StartDate, originalDue.AddDays(3)),
            CancellationToken.None);

        Assert.True(reporterResult.IsSuccess);
        Assert.Equal("New Title", task.Title);
        // Đổi nhiều trường nhưng chỉ phát ĐÚNG 1 TaskUpdatedEvent
        publisher.Verify(p => p.Publish(It.IsAny<TaskUpdatedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
