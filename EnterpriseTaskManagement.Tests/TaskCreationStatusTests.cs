using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.BulkImportTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class TaskCreationStatusTests
{
    [Fact]
    public async Task CreateTask_InReview_IsRejected()
    {
        var managerId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var reviewColumn = KanbanColumn.Create(board.Id, "Review", ColumnType.Review, 0).Value!;

        var projectRepository = new Mock<IProjectRepository>();
        projectRepository.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        var boardRepository = new Mock<IKanbanBoardRepository>();
        boardRepository.Setup(r => r.ExistsInProjectAsync(board.Id, project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var columnRepository = new Mock<IKanbanColumnRepository>();
        columnRepository.Setup(r => r.GetByIdAsync(reviewColumn.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reviewColumn);
        var taskRepository = new Mock<ITaskItemRepository>();
        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(managerId);

        var handler = new CreateTaskCommandHandler(
            projectRepository.Object,
            access.Object,
            new TaskScheduleValidator(taskRepository.Object, new Mock<ITaskDependencyRepository>().Object),
            new WipLimitChecker(taskRepository.Object),
            boardRepository.Object,
            columnRepository.Object,
            taskRepository.Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<ILogger<CreateTaskCommandHandler>>().Object,
            currentUser.Object,
            new Mock<IPublisher>().Object);

        var result = await handler.Handle(
            new CreateTaskCommand(
                project.Id, board.Id, reviewColumn.Id, "New task", "", TaskType.Task, TaskPriority.Medium,
                null, null, 0, 0, Array.Empty<Guid>(), Array.Empty<Guid>()),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Task.InvalidInitialStatus", result.Error.Code);
    }

    [Fact]
    public async Task BulkImport_WithoutTodoColumn_ReturnsExplicitValidationError()
    {
        var managerId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var inProgressColumn = KanbanColumn.Create(board.Id, "In progress", ColumnType.InProgress, 0).Value!;

        var projectRepository = new Mock<IProjectRepository>();
        projectRepository.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);
        var boardRepository = new Mock<IKanbanBoardRepository>();
        boardRepository.Setup(r => r.GetByProjectIdAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<KanbanBoard> { board });
        var columnRepository = new Mock<IKanbanColumnRepository>();
        columnRepository.Setup(r => r.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<KanbanColumn> { inProgressColumn });
        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(managerId);

        var handler = new BulkImportTasksCommandHandler(
            projectRepository.Object,
            boardRepository.Object,
            columnRepository.Object,
            new Mock<ITaskItemRepository>().Object,
            access.Object,
            new Mock<ITaskScheduleValidator>().Object,
            new Mock<IWipLimitChecker>().Object,
            currentUser.Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<IPublisher>().Object);

        using var file = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("Title\nTask one"));
        var result = await handler.Handle(new BulkImportTasksCommand(project.Id, file), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("BulkImport.TodoColumnRequired", result.Error.Code);
    }

    private static Project CreateActiveProject(Guid managerId)
    {
        var project = Project.Create(
            "CREATE-STATUS",
            "Create status project",
            "",
            Guid.NewGuid(),
            managerId,
            DateTime.UtcNow.Date.AddDays(-1),
            DateTime.UtcNow.Date.AddDays(30),
            ProjectPriority.Medium).Value!;
        project.Start();
        return project;
    }
}
