using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Dependency.AddTaskDependency;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class TaskDependencyDoneSuccessorTests
{
    [Fact]
    public async Task AddDependency_DoneSuccessorWithIncompletePredecessor_IsRejected()
    {
        var managerId = Guid.NewGuid();
        var project = Project.Create(
            "DEP-DONE",
            "Dependency Done test",
            "",
            Guid.NewGuid(),
            managerId,
            DateTime.UtcNow.Date.AddDays(-1),
            DateTime.UtcNow.Date.AddDays(30),
            ProjectPriority.Medium).Value!;
        project.Start();

        var predecessor = CreateTask(project.Id, "Incomplete predecessor", managerId);
        predecessor.ChangeStatus(TaskStatusEnum.InProgress);
        var successor = CreateTask(project.Id, "Done successor", managerId);
        successor.ChangeStatus(TaskStatusEnum.Done);

        var dependencyRepository = new Mock<ITaskDependencyRepository>();
        var taskRepository = new Mock<ITaskItemRepository>();
        taskRepository.Setup(repository => repository.GetByIdAsync(predecessor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(predecessor);
        taskRepository.Setup(repository => repository.GetByIdAsync(successor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(successor);
        var projectRepository = new Mock<IProjectRepository>();
        projectRepository.Setup(repository => repository.GetByIdAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        var accessService = new Mock<IProjectAccessService>();
        accessService.Setup(service => service.EnsureMemberOrManagerAsync(
                project.Id, managerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(user => user.UserId).Returns(managerId);

        var handler = new AddTaskDependencyCommandHandler(
            dependencyRepository.Object,
            taskRepository.Object,
            projectRepository.Object,
            accessService.Object,
            new Mock<ITaskScheduleValidator>().Object,
            currentUser.Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object);

        var result = await handler.Handle(
            new AddTaskDependencyCommand(
                predecessor.Id,
                successor.Id,
                DependencyType.FinishToStart),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Dependency.PredecessorIncompleteForDoneSuccessor", result.Error.Code);
        dependencyRepository.Verify(
            repository => repository.AddAsync(It.IsAny<TaskDependency>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static TaskItem CreateTask(Guid projectId, string title, Guid reporterId)
    {
        return TaskItem.Create(
            projectId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            title,
            "",
            TaskType.Task,
            TaskPriority.Medium,
            reporterId,
            null,
            null).Value!;
    }
}
