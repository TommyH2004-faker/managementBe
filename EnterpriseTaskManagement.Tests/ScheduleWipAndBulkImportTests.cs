using System.Text;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.UpdateProject;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.BulkImportTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Dependency.AddTaskDependency;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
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
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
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
    public async Task CreateTask_OnExpiredActiveProject_IsHardBlocked_AndReschedulePastExpiredEndNeedsExtend()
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

        var scheduleValidator = new TaskScheduleValidator(taskRepo.Object, new Mock<ITaskDependencyRepository>().Object);
        var handler = new CreateTaskCommandHandler(
            projectRepo.Object, access.Object,
            scheduleValidator,
            new WipLimitChecker(taskRepo.Object),
            boardRepo.Object, colRepo.Object, taskRepo.Object,
            new Mock<IUnitOfWork>().Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<ILogger<CreateTaskCommandHandler>>().Object, currentUser.Object, new Mock<IPublisher>().Object);

        // 1. 1A: Dự án Active đã quá hạn -> chặn tạo công việc mới ngay tại ProjectGuard
        var futureCmd = new CreateTaskCommand(
            project.Id, board.Id, todoCol.Id, "Task in expired project", "Desc", TaskType.Task, TaskPriority.Medium,
            DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(3), 2, 4, Array.Empty<Guid>(), Array.Empty<Guid>());
        var futureRes = await handler.Handle(futureCmd, CancellationToken.None);
        Assert.True(futureRes.IsFailure);
        Assert.Equal("Project.ExpiredCreateBlocked", futureRes.Error.Code);

        // 2. 1A: Dời hạn công việc quá hạn vượt quá EndDate của dự án đã hết hạn -> chặn Project.ExpiredNeedExtend
        var rescheduleOverEnd = await scheduleValidator.ValidateTaskScheduleAsync(
            project,
            start.AddDays(1),
            DateTime.UtcNow.Date.AddDays(3),
            rejectPastDueDate: false);
        Assert.True(rescheduleOverEnd.IsFailure);
        Assert.Equal("Project.ExpiredNeedExtend", rescheduleOverEnd.Error.Code);

        // 3. Sửa ngày nằm gọn trong [Project.StartDate, Project.EndDate] (của dự án đã hết hạn) khi update task cũ vẫn hợp lệ
        var withinExpiredBounds = await scheduleValidator.ValidateTaskScheduleAsync(
            project,
            start.AddDays(2),
            expiredEnd,
            rejectPastDueDate: false);
        Assert.True(withinExpiredBounds.IsSuccess);

        // 4. Dự án Active CHƯA quá hạn -> đặt DueDate > Project.EndDate bị chặn Task.DueDateAfterProject
        var activeNonExpired = CreateActiveProject(DateTime.UtcNow.Date.AddDays(-5), DateTime.UtcNow.Date.AddDays(10), managerId);
        projectRepo.Setup(r => r.GetByIdAsync(activeNonExpired.Id, It.IsAny<CancellationToken>())).ReturnsAsync(activeNonExpired);
        boardRepo.Setup(r => r.ExistsInProjectAsync(board.Id, activeNonExpired.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        access.Setup(a => a.EnsureMemberOrManagerAsync(activeNonExpired.Id, managerId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var overEndCmd = new CreateTaskCommand(
            activeNonExpired.Id, board.Id, todoCol.Id, "Task past active end", "Desc", TaskType.Task, TaskPriority.Medium,
            DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(20), 2, 4, Array.Empty<Guid>(), Array.Empty<Guid>());
        var overEndRes = await handler.Handle(overEndCmd, CancellationToken.None);
        Assert.True(overEndRes.IsFailure);
        Assert.Equal("Task.DueDateAfterProject", overEndRes.Error.Code);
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
    public async Task BulkImportTasks_Validates7ColumnsInOrder_DuplicateThenDateThenWip_AndIgnoresColumn8()
    {
        var managerId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date;
        var project = CreateActiveProject(start, start.AddDays(30), managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        todoCol.SetWipLimit(2); // Chỉ còn đúng 2 chỗ trống

        // S13: Import 7 cột, bỏ đọc cột 8 AssigneeEmails; giữ đúng thứ tự:
        // tiêu đề -> trùng -> parse ngày -> TaskScheduleValidator -> WIP (chỉ cộng dồn dòng hợp lệ)
        var csv =
            "Title,Description,Priority,StartDate,DueDate,StoryPoint,EstimateHour\n" +
            $"Import Hop Le 1,Mo ta 1,High,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},3,6,ignored@email.local\n" +
            $"Import Hop Le 2,Mo ta 2,Medium,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},2,4\n" +
            $"Import Hop Le 1,Trung tieu de,Low,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},1,2\n" +
            $"Import Qua Khu,Qua khu,Medium,{start.AddDays(-5):yyyy-MM-dd},{start.AddDays(-1):yyyy-MM-dd},1,2\n" +
            $"Import Vuot WIP,Vuot WIP,High,{start.AddDays(1):yyyy-MM-dd},{start.AddDays(5):yyyy-MM-dd},2,4\n";

        var addedTasks = new List<TaskItem>();
        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var boardRepo = new Mock<IKanbanBoardRepository>();
        boardRepo.Setup(r => r.GetByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanBoard> { board });

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(r => r.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { todoCol });

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetNextPositionAsync(todoCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.CountTasksInColumnExcludingAsync(todoCol.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.GetTitlesByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<string>());
        taskRepo.Setup(r => r.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()))
            .Callback<TaskItem, CancellationToken>((t, _) => addedTasks.Add(t))
            .Returns(Task.CompletedTask);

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
        Assert.Equal(5, result.Value.TotalRows);
        Assert.Equal(2, result.Value.SuccessCount);
        Assert.Equal(3, result.Value.FailedCount);
        Assert.Equal("Task.DuplicateInFile", result.Value.Errors[0].ErrorCode);
        Assert.Equal("Task.DueDateInPast", result.Value.Errors[1].ErrorCode);
        Assert.Equal("Task.WipLimitExceeded", result.Value.Errors[2].ErrorCode);
        // Cột 8 (nếu có) bị bỏ qua: tất cả task import đều chưa phân công
        Assert.All(addedTasks, t => Assert.Empty(t.Assignees));
    }

    [Fact]
    public async Task AddTaskDependency_And_UpdateTask_WithDateConflict_SucceedWithWarnings()
    {
        var managerId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date;
        var project = CreateActiveProject(start, start.AddDays(30), managerId);
        var boardId = Guid.NewGuid();
        var colId = Guid.NewGuid();

        // Predecessor kết thúc ngày +15, Successor bắt đầu ngày +10 -> lệch ngày Finish-to-Start
        var pred = TaskItem.Create(project.Id, boardId, colId, "Pred Task", "", TaskType.Task, TaskPriority.Medium, managerId, start.AddDays(1), start.AddDays(15)).Value!;
        var succ = TaskItem.Create(project.Id, boardId, colId, "Succ Task", "", TaskType.Task, TaskPriority.Medium, managerId, start.AddDays(10), start.AddDays(20)).Value!;
        var dep = TaskDependency.Create(pred.Id, succ.Id, DependencyType.FinishToStart, managerId).Value!;

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(pred.Id, It.IsAny<CancellationToken>())).ReturnsAsync(pred);
        taskRepo.Setup(r => r.GetByIdAsync(succ.Id, It.IsAny<CancellationToken>())).ReturnsAsync(succ);
        taskRepo.Setup(r => r.GetSubtasksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskItem>());

        var depRepo = new Mock<ITaskDependencyRepository>();
        depRepo.Setup(r => r.ExistsAsync(pred.Id, succ.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        depRepo.Setup(r => r.HasCycleAsync(pred.Id, succ.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        depRepo.Setup(r => r.GetPredecessorsAsync(succ.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { dep });
        depRepo.Setup(r => r.GetSuccessorsAsync(succ.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskDependency>());

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var scheduleValidator = new TaskScheduleValidator(taskRepo.Object, depRepo.Object);

        // 1. AddTaskDependencyCommandHandler thành công kèm warnings
        var addDepHandler = new AddTaskDependencyCommandHandler(
            depRepo.Object, taskRepo.Object, projRepo.Object, access.Object, scheduleValidator,
            currentUser.Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object);

        var addDepRes = await addDepHandler.Handle(new AddTaskDependencyCommand(pred.Id, succ.Id, DependencyType.FinishToStart), CancellationToken.None);
        Assert.True(addDepRes.IsSuccess);
        Assert.NotEmpty(addDepRes.Value.Warnings);

        // 2. UpdateTaskCommandHandler sửa ngày vẫn lệch -> thành công kèm warnings
        var updateHandler = new UpdateTaskCommandHandler(
            taskRepo.Object, projRepo.Object, access.Object, scheduleValidator,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, currentUser.Object, new Mock<IPublisher>().Object);

        var updateRes = await updateHandler.Handle(
            new UpdateTaskCommand(succ.Id, succ.Title, succ.Description, succ.Priority, start.AddDays(11), start.AddDays(22)),
            CancellationToken.None);
        Assert.True(updateRes.IsSuccess);
        Assert.NotEmpty(updateRes.Value.Warnings);
    }

    [Fact]
    public async Task BulkImportTasks_OnExpiredActiveProject_IsHardBlocked()
    {
        var managerId = Guid.NewGuid();
        var start = DateTime.UtcNow.Date.AddDays(-20);
        var expiredEnd = DateTime.UtcNow.Date.AddDays(-1);
        var project = CreateActiveProject(start, expiredEnd, managerId);
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;

        var csv =
            "Title,Description,Priority,StartDate,DueDate,StoryPoint,EstimateHour\n" +
            $"Import Han Tuong Lai,Bi chan do du an qua han,High,{DateTime.UtcNow.Date:yyyy-MM-dd},{DateTime.UtcNow.Date.AddDays(5):yyyy-MM-dd},2,4\n";

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var boardRepo = new Mock<IKanbanBoardRepository>();
        boardRepo.Setup(r => r.GetByProjectIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanBoard> { board });

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(r => r.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { todoCol });

        var taskRepo = new Mock<ITaskItemRepository>();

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

        Assert.True(result.IsFailure);
        Assert.Equal("Project.ExpiredCreateBlocked", result.Error.Code);
    }

    [Fact]
    public async Task TaskItemRepository_CountTasksOutsideProjectBounds_CatchesSingleSidedStartAndDueDates()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_bounds_{Guid.NewGuid():N}")
            .Options;
        await using var db = new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);

        var managerId = Guid.NewGuid();
        var baseDate = DateTime.UtcNow.Date;
        var project = CreateActiveProject(baseDate, baseDate.AddDays(30), managerId);
        var boardId = Guid.NewGuid();
        var colId = Guid.NewGuid();

        // Task chỉ có StartDate = +12 (không có DueDate) -> phải bị bắt khi co EndDate về +10
        var startOnlyExceeding = TaskItem.Create(project.Id, boardId, colId, "Start only late", "", TaskType.Task, TaskPriority.Medium, managerId, baseDate.AddDays(12), null).Value!;
        // Task chỉ có DueDate = +2 (không có StartDate) -> phải bị bắt khi đẩy StartDate lên +5
        var dueOnlyBeforeStart = TaskItem.Create(project.Id, boardId, colId, "Due only early", "", TaskType.Task, TaskPriority.Medium, managerId, null, baseDate.AddDays(2)).Value!;
        // Task đã Done ngoài khung ngày -> không bị tính vào đếm task chưa hoàn thành
        var doneTaskOutside = TaskItem.Create(project.Id, boardId, colId, "Done outside", "", TaskType.Task, TaskPriority.Medium, managerId, baseDate.AddDays(1), baseDate.AddDays(25)).Value!;
        doneTaskOutside.ChangeStatus(EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus.Done);

        db.Projects.Add(project);
        db.TaskItems.AddRange(startOnlyExceeding, dueOnlyBeforeStart, doneTaskOutside);
        await db.SaveChangesAsync();

        var access = new Mock<IProjectAccessService>();
        var repo = new TaskItemRepository(db, access.Object);

        Assert.Equal(1, await repo.CountTasksExceedingEndDateAsync(project.Id, baseDate.AddDays(10)));
        Assert.Equal(1, await repo.CountTasksBeforeStartDateAsync(project.Id, baseDate.AddDays(5)));
    }

    [Fact]
    public async Task CalendarRepository_ReturnsUndatedTaskWithCreatedAt_AndAppliesProjectScope()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_cal_{Guid.NewGuid():N}")
            .Options;
        await using var db = new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);

        var managerId = Guid.NewGuid();
        var project = CreateActiveProject(DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(20), managerId);
        var undatedTask = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Task Không Ngày", "Desc", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
        db.Projects.Add(project);
        db.TaskItems.Add(undatedTask);
        await db.SaveChangesAsync();

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.ApplyScope(It.IsAny<IQueryable<Project>>()))
            .Returns((IQueryable<Project> q) => q.Where(p => p.Id == project.Id));

        var repo = new CalendarRepository(db, access.Object);

        // Task không có cả StartDate lẫn DueDate được tách sang GetUnscheduledTasksAsync (không dùng CreatedAt trong GetCalendarTasksAsync)
        var inScheduled = await repo.GetCalendarTasksAsync(
            DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), null, onlyMine: false, managerId);
        Assert.Empty(inScheduled);

        var unscheduled = await repo.GetUnscheduledTasksAsync(
            null, onlyMine: false, managerId);
        Assert.Single(unscheduled);
        Assert.Equal(undatedTask.Id, unscheduled[0].Id);
        Assert.Null(unscheduled[0].StartDate);
        Assert.Null(unscheduled[0].DueDate);
        Assert.Equal(undatedTask.CreatedAt, unscheduled[0].CreatedAt);
    }
}
