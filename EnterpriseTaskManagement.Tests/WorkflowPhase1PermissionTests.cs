using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.ApproveTaskReview;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.ReviewApproval.RejectTaskReview;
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
using Microsoft.Extensions.Options;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class WorkflowPhase1PermissionTests
{
    private static (Project project, KanbanBoard board, KanbanColumn todoCol, KanbanColumn inProgCol, KanbanColumn reviewCol, KanbanColumn doneCol) SetupBoard(Guid managerId)
    {
        var project = Project.Create("P1", "Project Phase1", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start();
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", ColumnType.Todo, 0).Value!;
        var inProgCol = KanbanColumn.Create(board.Id, "InProgress", ColumnType.InProgress, 1).Value!;
        var reviewCol = KanbanColumn.Create(board.Id, "Review", ColumnType.Review, 2).Value!;
        var doneCol = KanbanColumn.Create(board.Id, "Done", ColumnType.Done, 3).Value!;
        return (project, board, todoCol, inProgCol, reviewCol, doneCol);
    }

    private static TaskItem CreateTaskInColumn(Project project, KanbanBoard board, KanbanColumn col, TaskStatusEnum status, Guid reporterId, params Guid[] assignees)
    {
        var task = TaskItem.Create(project.Id, board.Id, col.Id, "Task Workflow", "Desc", TaskType.Task, TaskPriority.Medium, reporterId, null, null).Value!;
        task.ChangeStatus(status);
        foreach (var a in assignees)
            task.AddAssignee(a, reporterId);
        return task;
    }

    private static MoveTaskCommandHandler BuildMoveHandler(
        Project project,
        TaskItem task,
        KanbanColumn targetCol,
        Guid actorId,
        bool isAdmin,
        bool isMember = true,
        bool isPmViaService = false)
    {
        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        taskRepo.Setup(r => r.GetSubtasksAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskItem>());
        taskRepo.Setup(r => r.ReorderAsync(targetCol.Id, task.Id, It.IsAny<int>(), It.IsAny<TaskStatusEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid colId, Guid _, int pos, TaskStatusEnum newSt, CancellationToken _) =>
            {
                task.MoveToColumn(colId, pos, newSt);
                return task;
            });

        var checklistRepo = new Mock<IChecklistRepository>();
        checklistRepo.Setup(r => r.GetByTaskIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Checklist>());

        var depRepo = new Mock<ITaskDependencyRepository>();
        depRepo.Setup(r => r.GetPredecessorsAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskDependency>());

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isMember ? Result.Success() : Result.Failure(new Error("Project.NotMember", "Not member", ErrorType.Forbidden)));
        access.Setup(a => a.IsProjectManagerAsync(project.Id, actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isPmViaService || project.ManagerId == actorId);

        var wip = new Mock<IWipLimitChecker>();
        wip.Setup(w => w.EnsureCanAddAsync(targetCol, 1, task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByIdAsync(targetCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(targetCol);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(actorId);
        currentUser.Setup(u => u.IsAdmin).Returns(isAdmin);

        return new MoveTaskCommandHandler(
            taskRepo.Object,
            checklistRepo.Object,
            depRepo.Object,
            projRepo.Object,
            access.Object,
            wip.Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            colRepo.Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            new Mock<IPublisher>().Object,
            Options.Create(new TaskRulesOptions()));
    }

    [Fact]
    public async Task Employee_CanMoveFreely_BetweenTodoInProgressAndReview_ButCannotMoveToOrFromDone()
    {
        var pmId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, reviewCol, doneCol) = SetupBoard(pmId);
        var task = CreateTaskInColumn(project, board, todoCol, TaskStatusEnum.Todo, employeeId, employeeId);

        // Todo -> InProgress (OK)
        var toInProg = await BuildMoveHandler(project, task, inProgCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(toInProg.IsSuccess);
        Assert.Equal(TaskStatusEnum.InProgress, task.Status);

        // InProgress -> Todo (OK)
        var backToTodo = await BuildMoveHandler(project, task, todoCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, todoCol.Id, 0), CancellationToken.None);
        Assert.True(backToTodo.IsSuccess);
        Assert.Equal(TaskStatusEnum.Todo, task.Status);

        // Todo -> Review trực tiếp (OK theo luật mới A)
        var directToReview = await BuildMoveHandler(project, task, reviewCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, reviewCol.Id, 0), CancellationToken.None);
        Assert.True(directToReview.IsSuccess);
        Assert.Equal(TaskStatusEnum.Review, task.Status);

        // Employee rút Review -> Todo (OK theo luật mới A)
        var withdrawToTodo = await BuildMoveHandler(project, task, todoCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, todoCol.Id, 0), CancellationToken.None);
        Assert.True(withdrawToTodo.IsSuccess);
        Assert.Equal(TaskStatusEnum.Todo, task.Status);

        // Todo -> Review -> InProgress (OK theo luật mới A)
        Assert.True((await BuildMoveHandler(project, task, reviewCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, reviewCol.Id, 0), CancellationToken.None)).IsSuccess);
        var withdrawToInProg = await BuildMoveHandler(project, task, inProgCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(withdrawToInProg.IsSuccess);
        Assert.Equal(TaskStatusEnum.InProgress, task.Status);

        // InProgress -> Review -> Done bởi Employee vẫn BỊ CHẶN 403
        Assert.True((await BuildMoveHandler(project, task, reviewCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, reviewCol.Id, 0), CancellationToken.None)).IsSuccess);
        var toDoneByEmp = await BuildMoveHandler(project, task, doneCol, employeeId, false)
            .Handle(new MoveTaskCommand(task.Id, doneCol.Id, 0), CancellationToken.None);
        Assert.True(toDoneByEmp.IsFailure);
        Assert.Equal("Task.ReviewApprovalRequired", toDoneByEmp.Error.Code);
        Assert.Equal(ErrorType.Forbidden, toDoneByEmp.Error.Type);
    }

    [Fact]
    public async Task EmployeeAndReporter_CannotApproveOrReject_ViaReviewEndpoints()
    {
        var pmId = Guid.NewGuid();
        var reporterEmployeeId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var (project, board, _, inProgCol, reviewCol, doneCol) = SetupBoard(pmId);
        var task = CreateTaskInColumn(project, board, reviewCol, TaskStatusEnum.Review, reporterEmployeeId, assigneeId);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        var colRepo = new Mock<IKanbanColumnRepository>();
        colRepo.Setup(c => c.GetByBoardIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<KanbanColumn> { inProgCol, reviewCol, doneCol });
        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        foreach (var actorId in new[] { reporterEmployeeId, assigneeId })
        {
            var currentUser = new Mock<ICurrentUser>();
            currentUser.Setup(u => u.UserId).Returns(actorId);
            currentUser.Setup(u => u.IsAdmin).Returns(false);

            var approveHandler = new ApproveTaskReviewCommandHandler(
                taskRepo.Object, colRepo.Object, projRepo.Object, currentUser.Object,
                new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
                new Mock<IMediator>().Object, new Mock<IUnitOfWork>().Object);
            var approveRes = await approveHandler.Handle(new ApproveTaskReviewCommand(task.Id), CancellationToken.None);
            Assert.True(approveRes.IsFailure);
            Assert.Equal("Task.ReviewApprovalRequired", approveRes.Error.Code);
            Assert.Equal(ErrorType.Forbidden, approveRes.Error.Type);

            var rejectHandler = new RejectTaskReviewCommandHandler(
                taskRepo.Object, colRepo.Object, projRepo.Object, currentUser.Object,
                new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
                new Mock<IMediator>().Object, new Mock<ITaskNotificationRecipientResolver>().Object,
                new Mock<INotificationService>().Object, new Mock<IUnitOfWork>().Object);
            var rejectRes = await rejectHandler.Handle(new RejectTaskReviewCommand(task.Id, "Cần chỉnh sửa lại"), CancellationToken.None);
            Assert.True(rejectRes.IsFailure);
            Assert.Equal("Task.ReviewApprovalRequired", rejectRes.Error.Code);
            Assert.Equal(ErrorType.Forbidden, rejectRes.Error.Type);
        }
    }

    [Fact]
    public async Task Reopen_BlockedForEmployeeAndReporter_AllowedForPmAndAdmin_OnlyToInProgress()
    {
        var pmId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        var (project, board, todoCol, inProgCol, reviewCol, doneCol) = SetupBoard(pmId);
        var task = CreateTaskInColumn(project, board, doneCol, TaskStatusEnum.Done, reporterId);

        // Reporter (Employee) không được Reopen
        var empReopen = await BuildMoveHandler(project, task, inProgCol, reporterId, false)
            .Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(empReopen.IsFailure);
        Assert.Equal("Task.ReopenFromDoneForbidden", empReopen.Error.Code);
        Assert.Equal(ErrorType.Forbidden, empReopen.Error.Type);

        // PM kéo Done -> Todo bị chặn (chỉ được về InProgress)
        var pmToTodo = await BuildMoveHandler(project, task, todoCol, pmId, false)
            .Handle(new MoveTaskCommand(task.Id, todoCol.Id, 0), CancellationToken.None);
        Assert.True(pmToTodo.IsFailure);
        Assert.Equal("Task.ReopenMustReturnToInProgress", pmToTodo.Error.Code);

        // PM kéo Done -> Review bị chặn
        var pmToReview = await BuildMoveHandler(project, task, reviewCol, pmId, false)
            .Handle(new MoveTaskCommand(task.Id, reviewCol.Id, 0), CancellationToken.None);
        Assert.True(pmToReview.IsFailure);
        Assert.Equal("Task.ReopenMustReturnToInProgress", pmToReview.Error.Code);

        // PM Reopen Done -> InProgress thành công
        var pmToInProg = await BuildMoveHandler(project, task, inProgCol, pmId, false)
            .Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(pmToInProg.IsSuccess);
        Assert.Equal(TaskStatusEnum.InProgress, task.Status);

        // Admin Reopen Done -> InProgress thành công trên toàn hệ thống
        task.ChangeStatus(TaskStatusEnum.Done);
        var adminReopen = await BuildMoveHandler(project, task, inProgCol, adminId, true)
            .Handle(new MoveTaskCommand(task.Id, inProgCol.Id, 0), CancellationToken.None);
        Assert.True(adminReopen.IsSuccess);
        Assert.Equal(TaskStatusEnum.InProgress, task.Status);
    }

    [Fact]
    public async Task DeleteTask_BlocksEmployeeAndDoneTask_AllowsPmAfterReopen_AndBlocksCrossProjectPm()
    {
        var pmAId = Guid.NewGuid();
        var pmBId = Guid.NewGuid();
        var employeeReporterId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var (projectA, boardA, _, inProgColA, _, doneColA) = SetupBoard(pmAId);
        var task = CreateTaskInColumn(projectA, boardA, doneColA, TaskStatusEnum.Done, employeeReporterId, employeeReporterId);

        DeleteTaskCommandHandler BuildDeleteHandler(Guid actorId, bool isAdmin)
        {
            var taskRepo = new Mock<ITaskItemRepository>();
            taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
            var projRepo = new Mock<IProjectRepository>();
            projRepo.Setup(r => r.GetByIdAsync(projectA.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projectA);
            var access = new Mock<IProjectAccessService>();
            access.Setup(a => a.IsProjectManagerAsync(projectA.Id, actorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(projectA.ManagerId == actorId);
            var currentUser = new Mock<ICurrentUser>();
            currentUser.Setup(u => u.UserId).Returns(actorId);
            currentUser.Setup(u => u.IsAdmin).Returns(isAdmin);
            var resolver = new Mock<ITaskNotificationRecipientResolver>();
            resolver.Setup(r => r.ResolveAsync(task.Id, actorId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Guid>());

            return new DeleteTaskCommandHandler(
                taskRepo.Object, projRepo.Object, access.Object,
                new Mock<IUnitOfWork>().Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
                currentUser.Object, resolver.Object, new Mock<IPublisher>().Object);
        }

        // 1. Employee (kể cả là Reporter + Assignee) không thể xóa Task
        var empRes = await BuildDeleteHandler(employeeReporterId, false).Handle(new DeleteTaskCommand(task.Id), CancellationToken.None);
        Assert.True(empRes.IsFailure);
        Assert.Equal("Task.DeleteForbidden", empRes.Error.Code);
        Assert.Equal(ErrorType.Forbidden, empRes.Error.Type);

        // 2. PM Project B không thể xóa Task thuộc Project A
        var pmBRes = await BuildDeleteHandler(pmBId, false).Handle(new DeleteTaskCommand(task.Id), CancellationToken.None);
        Assert.True(pmBRes.IsFailure);
        Assert.Equal("Task.DeleteForbidden", pmBRes.Error.Code);

        // 3. PM Project A không thể xóa Task đang Done trước khi Reopen
        var pmDoneRes = await BuildDeleteHandler(pmAId, false).Handle(new DeleteTaskCommand(task.Id), CancellationToken.None);
        Assert.True(pmDoneRes.IsFailure);
        Assert.Equal("Task.CannotDeleteDoneTask", pmDoneRes.Error.Code);

        // 4. PM Reopen Task Done -> InProgress, sau đó Delete thành công
        var reopenRes = await BuildMoveHandler(projectA, task, inProgColA, pmAId, false)
            .Handle(new MoveTaskCommand(task.Id, inProgColA.Id, 0), CancellationToken.None);
        Assert.True(reopenRes.IsSuccess);
        Assert.Equal(TaskStatusEnum.InProgress, task.Status);

        var pmDeleteRes = await BuildDeleteHandler(pmAId, false).Handle(new DeleteTaskCommand(task.Id), CancellationToken.None);
        Assert.True(pmDeleteRes.IsSuccess);

        // 5. Admin xóa Task chưa Done thành công
        var task2 = CreateTaskInColumn(projectA, boardA, inProgColA, TaskStatusEnum.InProgress, employeeReporterId);
        var taskRepo2 = new Mock<ITaskItemRepository>();
        taskRepo2.Setup(r => r.GetByIdAsync(task2.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task2);
        var projRepo2 = new Mock<IProjectRepository>();
        projRepo2.Setup(r => r.GetByIdAsync(projectA.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projectA);
        var currentUserAdmin = new Mock<ICurrentUser>();
        currentUserAdmin.Setup(u => u.UserId).Returns(adminId);
        currentUserAdmin.Setup(u => u.IsAdmin).Returns(true);
        var resolver2 = new Mock<ITaskNotificationRecipientResolver>();
        resolver2.Setup(r => r.ResolveAsync(task2.Id, adminId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Guid>());
        var adminDeleteHandler = new DeleteTaskCommandHandler(
            taskRepo2.Object, projRepo2.Object, new Mock<IProjectAccessService>().Object,
            new Mock<IUnitOfWork>().Object, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            currentUserAdmin.Object, resolver2.Object, new Mock<IPublisher>().Object);
        var adminDeleteRes = await adminDeleteHandler.Handle(new DeleteTaskCommand(task2.Id), CancellationToken.None);
        Assert.True(adminDeleteRes.IsSuccess);
    }

    [Fact]
    public async Task CreateBoard_BlocksEmployeeAndOtherProjectPm_AllowsProjectPmAndAdmin()
    {
        var pmId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var (project, _, _, _, _, _) = SetupBoard(pmId);

        CreateBoardCommandHandler BuildCreateBoardHandler(Guid actorId, bool isAdmin)
        {
            var projRepo = new Mock<IProjectRepository>();
            projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
            var access = new Mock<IProjectAccessService>();
            access.Setup(a => a.IsProjectManagerAsync(project.Id, actorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(project.ManagerId == actorId);
            var currentUser = new Mock<ICurrentUser>();
            currentUser.Setup(u => u.UserId).Returns(actorId);
            currentUser.Setup(u => u.IsAdmin).Returns(isAdmin);

            return new CreateBoardCommandHandler(
                new Mock<IKanbanBoardRepository>().Object,
                projRepo.Object,
                access.Object,
                currentUser.Object,
                new Mock<IAuditTrail>().Object,
                new Mock<IActivityTrail>().Object,
                new Mock<IUnitOfWork>().Object);
        }

        // Employee bị chặn
        var empRes = await BuildCreateBoardHandler(employeeId, false)
            .Handle(new CreateBoardCommand(project.Id, "Board Mới", ""), CancellationToken.None);
        Assert.True(empRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, empRes.Error.Type);

        // PM của đúng Project thành công
        var pmRes = await BuildCreateBoardHandler(pmId, false)
            .Handle(new CreateBoardCommand(project.Id, "Board Sprint 2", ""), CancellationToken.None);
        Assert.True(pmRes.IsSuccess);

        // Admin thành công
        var adminRes = await BuildCreateBoardHandler(adminId, true)
            .Handle(new CreateBoardCommand(project.Id, "Board Admin", ""), CancellationToken.None);
        Assert.True(adminRes.IsSuccess);
    }
}
