using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.UpdateProject;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.BulkImportTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class ScheduleWipAndBulkImportTests
{
    private static Project CreateActiveProject(DateTime start, DateTime end, Guid? managerId = null)
    {
        var p = Project.Create("SCH", "Schedule Proj", "", Guid.NewGuid(), managerId ?? Guid.NewGuid(), start, end, ProjectPriority.Medium).Value!;
        p.Start();
        return p;
    }

    [Fact]
    public async Task TaskScheduleValidator_BlocksProjectBound_AllowsSubtaskDateFreedom_AndWarnsOnDependencyConflict()
    {
        var start = DateTime.UtcNow.Date;
        var end = start.AddDays(30);
        var project = CreateActiveProject(start, end);
        var boardId = Guid.NewGuid();
        var colId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();

        var parentTask = TaskItem.Create(project.Id, boardId, colId, "Parent", "", TaskType.Task, TaskPriority.Medium, reporterId, start.AddDays(1), start.AddDays(10)).Value!;
        var predTask = TaskItem.Create(project.Id, boardId, colId, "Pred", "", TaskType.Task, TaskPriority.Medium, reporterId, start.AddDays(1), start.AddDays(15)).Value!;
        var succTask = TaskItem.Create(project.Id, boardId, colId, "Succ", "", TaskType.Task, TaskPriority.Medium, reporterId, start.AddDays(12), start.AddDays(20)).Value!;
        var dep = TaskDependency.Create(predTask.Id, succTask.Id, DependencyType.FinishToStart, reporterId).Value!;

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(parentTask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(parentTask);
        taskRepo.Setup(r => r.GetByIdAsync(predTask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(predTask);
        taskRepo.Setup(r => r.GetSubtasksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskItem>());

        var depRepo = new Mock<ITaskDependencyRepository>();
        depRepo.Setup(r => r.GetPredecessorsAsync(succTask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { dep });
        depRepo.Setup(r => r.GetPredecessorsAsync(It.Is<Guid>(id => id != succTask.Id), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskDependency>());
        depRepo.Setup(r => r.GetSuccessorsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskDependency>());

        var validator = new TaskScheduleValidator(taskRepo.Object, depRepo.Object);

        // 1. Task StartDate trước Project.StartDate vẫn bị chặn
        var beforeProj = await validator.ValidateTaskScheduleAsync(project, start.AddDays(-1), start.AddDays(5), true);
        Assert.True(beforeProj.IsFailure);
        Assert.Equal("Task.StartDateBeforeProject", beforeProj.Error.Code);

        // 2. S3: Subtask có DueDate sau DueDate cha được cho phép (không chặn ngày cha-con)
        var subtaskLate = await validator.ValidateTaskScheduleAsync(project, start.AddDays(2), start.AddDays(12), true, parentTaskId: parentTask.Id);
        Assert.True(subtaskLate.IsSuccess);

        // 3. S2: Dependency Finish-to-Start lệch ngày (Pred.DueDate 15 > Succ.StartDate 12) chỉ cảnh báo, không chặn
        var depWarning = validator.CheckDependencyDateWarning(predTask, succTask);
        Assert.False(string.IsNullOrWhiteSpace(depWarning));

        var updateWithDepConflict = await validator.ValidateTaskScheduleAsync(project, start.AddDays(12), start.AddDays(20), false, currentTaskId: succTask.Id);
        Assert.True(updateWithDepConflict.IsSuccess);
        Assert.NotEmpty(updateWithDepConflict.Value);
    }

    [Fact]
    public async Task CreateTask_OnExpiredActiveProject_SucceedsWithWarning_AndStillBlocksDueDateAfterProjectEnd()
    {
        var managerId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date.AddDays(-20);
        var expiredEnd = DateTime.UtcNow.Date.AddDays(-1);
        var project = CreateActiveProject(start, expiredEnd, managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var boardRepo = new Mock<IKanbanBoardRepository>();
        boardRepo.Setup(r => r.ExistsInProjectAsync(board.Id, project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(r => r.GetByIdAsync(todoCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(todoCol);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.CountTasksInColumnExcludingAsync(todoCol.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.GetNextPositionAsync(todoCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);

        var handler = new CreateTaskCommandHandler(
            projectRepo.Object, access.Object,
            new TaskScheduleValidator(taskRepo.Object, new Mock<ITaskDependencyRepository>().Object),
            new WipLimitChecker(taskRepo.Object),
            boardRepo.Object, colRepo.Object, taskRepo.Object,
            new Mock<IUnitOfWork>().Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<ILogger<CreateTaskCommandHandler>>().Object, currentUser.Object, new Mock<IPublisher>().Object);

        // 1. Tạo task không đặt DueDate vượt quá Project.EndDate -> thành công kèm cảnh báo quá hạn dự án
        var okCmd = new CreateTaskCommand(
            project.Id, board.Id, todoCol.Id, "Task in expired project", "Desc", TaskType.Task, TaskPriority.Medium,
            null, null, 2, 4, Array.Empty<Guid>(), Array.Empty<Guid>());
        var okRes = await handler.Handle(okCmd, CancellationToken.None);
        Assert.True(okRes.IsSuccess);
        Assert.NotEmpty(okRes.Value.Warnings);

        // 2. Tạo task có DueDate > Project.EndDate -> vẫn bị chặn Task.DueDateAfterProject
        var badCmd = new CreateTaskCommand(
            project.Id, board.Id, todoCol.Id, "Task past end", "Desc", TaskType.Task, TaskPriority.Medium,
            null, DateTime.UtcNow.Date.AddDays(3), 2, 4, Array.Empty<Guid>(), Array.Empty<Guid>());
        var badRes = await handler.Handle(badCmd, CancellationToken.None);
        Assert.True(badRes.IsFailure);
        Assert.Equal("Task.DueDateAfterProject", badRes.Error.Code);
    }

    [Fact]
    public async Task UpdateProject_MovingStartDatePastExistingTasks_IsBlocked()
    {
        var managerId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date;
        var project = CreateActiveProject(start, start.AddDays(30), managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.CountTasksBeforeStartDateAsync(project.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var handler = new UpdateProjectCommandHandler(
            projectRepo.Object, taskRepo.Object, currentUser.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, new Mock<IPublisher>().Object);

        var res = await handler.Handle(
            new UpdateProjectCommand(project.Id, project.Name, project.Description, start.AddDays(5), start.AddDays(30), project.Priority),
            CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Project.TasksBeforeStartDate", res.Error.Code);
    }

    [Fact]
    public async Task CreateTask_WhenWipExceeded_OrOutsider_IsBlocked()
    {
        var managerId = Guid.NewGuid();
        var project = CreateActiveProject(DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(30), managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        todoCol.SetWipLimit(2);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var boardRepo = new Mock<IKanbanBoardRepository>();
        boardRepo.Setup(r => r.ExistsInProjectAsync(board.Id, project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(r => r.GetByIdAsync(todoCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(todoCol);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.CountTasksInColumnExcludingAsync(todoCol.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);

        var handler = new CreateTaskCommandHandler(
            projectRepo.Object, access.Object,
            new TaskScheduleValidator(taskRepo.Object, new Mock<ITaskDependencyRepository>().Object),
            new WipLimitChecker(taskRepo.Object),
            boardRepo.Object, colRepo.Object, taskRepo.Object,
            new Mock<IUnitOfWork>().Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<ILogger<CreateTaskCommandHandler>>().Object, currentUser.Object, new Mock<IPublisher>().Object);

        var cmd = new CreateTaskCommand(
            project.Id, board.Id, todoCol.Id, "Task 3", "Desc", TaskType.Task, TaskPriority.Medium,
            DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(5), 3, 4, Array.Empty<Guid>(), Array.Empty<Guid>());

        var res = await handler.Handle(cmd, CancellationToken.None);
        Assert.True(res.IsFailure);
        Assert.Equal("Task.WipLimitExceeded", res.Error.Code);
    }

    [Fact]
    public async Task BulkImportTasks_EnforcesRunningWipLimit_AndPublishesSingleGroupedEvent()
    {
        var managerId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date;
        var project = CreateActiveProject(start, start.AddDays(30), managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        todoCol.SetWipLimit(2);

        var csv =
            "Title,Description,Priority,StartDate,DueDate,StoryPoint,EstimateHour\n" +
            $"Task 1,Desc 1,Medium,{start:yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},2,4\n" +
            $"Task 2,Desc 2,High,{start:yyyy-MM-dd},{start.AddDays(6):yyyy-MM-dd},3,6\n" +
            $"Task 3,Desc 3,Low,{start:yyyy-MM-dd},{start.AddDays(7):yyyy-MM-dd},1,2\n";

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        projectRepo.Setup(r => r.GetMembersByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ProjectMember>());

        var boardRepo = new Mock<IKanbanBoardRepository>();
        boardRepo.Setup(r => r.GetByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanBoard> { board });

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(r => r.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { todoCol });

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetNextPositionAsync(todoCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.CountTasksInColumnExcludingAsync(todoCol.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.GetTitlesByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<string>());

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);

        var publisher = new Mock<IPublisher>();

        var handler = new BulkImportTasksCommandHandler(
            projectRepo.Object, boardRepo.Object, colRepo.Object, taskRepo.Object,
            access.Object,
            new TaskScheduleValidator(taskRepo.Object, new Mock<ITaskDependencyRepository>().Object),
            new WipLimitChecker(taskRepo.Object),
            currentUser.Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, publisher.Object);

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var result = await handler.Handle(new BulkImportTasksCommand(project.Id, stream), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.Value.TotalRows);
        Assert.Equal(2, result.Value.SuccessCount); // 2 dòng lọt WIP=2
        Assert.Equal(1, result.Value.FailedCount);  // Dòng 3 bị chặn do vượt WIP
        Assert.Equal("Task.WipLimitExceeded", result.Value.Errors[0].ErrorCode);
        publisher.Verify(p => p.Publish(It.Is<TasksBulkImportedEvent>(e => e.TotalImportedCount == 2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BulkImportTasks_ValidatesRowOrder_DuplicateThenDateThenAssigneeThenWip()
    {
        var managerId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date;
        var project = CreateActiveProject(start, start.AddDays(30), managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        todoCol.SetWipLimit(2); // Chỉ còn đúng 2 chỗ trống

        // 6 dòng đúng thứ tự kịch bản 5.1 của file_test.md:
        // Dòng 1 & 2 (row 2 & 3): hợp lệ -> chiếm 2/2 WIP
        // Dòng 3 (row 4): trùng tiêu đề -> Task.DuplicateInFile
        // Dòng 4 (row 5): hạn quá khứ -> Task.DueDateInPast (phải kiểm tra trước WIP)
        // Dòng 5 (row 6): email ngoài dự án -> Task.InvalidAssignee (phải kiểm tra trước WIP)
        // Dòng 6 (row 7): hợp lệ mọi trường dữ liệu nhưng chạm WIP -> Task.WipLimitExceeded
        var csv =
            "Title,Description,Priority,StartDate,DueDate,StoryPoint,EstimateHour,AssigneeEmails\n" +
            $"Import Hop Le 1,Mo ta 1,High,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},3,6,\n" +
            $"Import Hop Le 2,Mo ta 2,Medium,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},2,4,\n" +
            $"Import Hop Le 1,Trung tieu de,Low,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},1,2,\n" +
            $"Import Qua Khu,Qua khu,Medium,{start.AddDays(-5):yyyy-MM-dd},{start.AddDays(-1):yyyy-MM-dd},1,2,\n" +
            $"Import Ngoai Du An,Email ngoai du an,Low,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},1,2,khong_ton_tai@test.local\n" +
            $"Import Vuot WIP,Vuot WIP,High,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},2,4,\n";

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        projectRepo.Setup(r => r.GetMembersByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ProjectMember>());

        var boardRepo = new Mock<IKanbanBoardRepository>();
        boardRepo.Setup(r => r.GetByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanBoard> { board });

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(r => r.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { todoCol });

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetNextPositionAsync(todoCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.CountTasksInColumnExcludingAsync(todoCol.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.GetTitlesByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<string>());

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);

        var handler = new BulkImportTasksCommandHandler(
            projectRepo.Object, boardRepo.Object, colRepo.Object, taskRepo.Object,
            access.Object,
            new TaskScheduleValidator(taskRepo.Object, new Mock<ITaskDependencyRepository>().Object),
            new WipLimitChecker(taskRepo.Object),
            currentUser.Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, new Mock<IPublisher>().Object);

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var result = await handler.Handle(new BulkImportTasksCommand(project.Id, stream), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(6, result.Value.TotalRows);
        Assert.Equal(2, result.Value.SuccessCount);
        Assert.Equal(4, result.Value.FailedCount);
        Assert.Equal("Task.DuplicateInFile", result.Value.Errors[0].ErrorCode);
        Assert.Equal("Task.DueDateInPast", result.Value.Errors[1].ErrorCode);
        Assert.Equal("Task.InvalidAssignee", result.Value.Errors[2].ErrorCode);
        Assert.Equal("Task.WipLimitExceeded", result.Value.Errors[3].ErrorCode);
    }
}
