using System.Reflection;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Features.AIAssistant.Commands.BreakdownTask;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CompleteCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.DeleteCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.ReopenCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.UpdateCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ChangeCheckListItemOrder;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CompleteCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CreateCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.DeleteCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.ReopenCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.UpdateCheckListItem;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskMoveEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class ChecklistDoneLockAndReviewDoneTests
{
    private static void AttachItemsToChecklist(Checklist checklist, params ChecklistItem[] items)
    {
        var field = typeof(Checklist).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var list = (List<ChecklistItem>)field.GetValue(checklist)!;
        list.Clear();
        list.AddRange(items);
    }

    // =========================================================================
    // A. Checklist Notification – Phương án 1A (Trạng thái tổng thể Checklist)
    // =========================================================================

    [Fact]
    public async Task ChecklistNotification_5Items_EmitsCompletedOnlyOn5th_AndReopenedOnlyFromCompleted_WhileAlwaysLoggingActivity()
    {
        var actorId = Guid.NewGuid();
        var task = TaskItem.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Task 5 Items", "", TaskType.Task, TaskPriority.Medium, actorId, null, null).Value!;
        task.ChangeStatus(TaskStatusEnum.InProgress);

        var checklist = Checklist.Create(task.Id, "Checklist Kiểm Thử").Value!;
        var items = Enumerable.Range(0, 5)
            .Select(idx => ChecklistItem.Create(checklist.Id, $"Mục {idx + 1}", idx).Value!)
            .ToList();

        var itemRepo = new Mock<IChecklistItemRepository>();
        foreach (var it in items)
        {
            var captured = it;
            itemRepo.Setup(r => r.GetByIdAsync(captured.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => captured);
        }
        itemRepo.Setup(r => r.GetByChecklistIdAsync(checklist.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => items.Where(x => !x.IsDeleted).ToList());

        var clRepo = new Mock<IChecklistRepository>();
        clRepo.Setup(r => r.GetByIdAsync(checklist.Id, It.IsAny<CancellationToken>())).ReturnsAsync(checklist);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(actorId);

        var activity = new Mock<IActivityTrail>();
        var audit = new Mock<IAuditTrail>();
        var uow = new Mock<IUnitOfWork>();
        var publisher = new Mock<IPublisher>();

        var completeHandler = new CompleteChecklistItemHandler(
            itemRepo.Object, clRepo.Object, activity.Object, uow.Object,
            taskRepo.Object, currentUser.Object, publisher.Object);

        var reopenHandler = new ReopenChecklistItemHandler(
            itemRepo.Object, clRepo.Object, uow.Object, audit.Object, activity.Object,
            taskRepo.Object, currentUser.Object, publisher.Object);

        // 1. Tick mục 1..4 trong 5 mục -> KHÔNG phát Notification, ActivityLog vẫn ghi đủ 4 lần
        for (int i = 0; i < 4; i++)
        {
            var res = await completeHandler.Handle(new CompleteChecklistItemCommand(items[i].Id), CancellationToken.None);
            Assert.True(res.IsSuccess);
        }

        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.False(checklist.IsCompleted);
        activity.Verify(a => a.RecordAsync(
            ActivityType.ChecklistChanged, task.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Exactly(4));

        // 2. Bỏ tick 1 mục khi Checklist vốn chưa hoàn thành (4/5 -> 3/5) -> KHÔNG phát Notification, ActivityLog vẫn ghi
        var untickIncompleteRes = await reopenHandler.Handle(new ReopenChecklistItemCommand(items[1].Id), CancellationToken.None);
        Assert.True(untickIncompleteRes.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        activity.Verify(a => a.RecordAsync(
            ActivityType.ChecklistChanged, task.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Exactly(5));

        // 3. Tick lại mục 2 (4/5 -> không phát) rồi tick mục 5/5 -> phát ĐÚNG 1 TASK_CHECKLIST_COMPLETED
        await completeHandler.Handle(new CompleteChecklistItemCommand(items[1].Id), CancellationToken.None);
        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        var fifthRes = await completeHandler.Handle(new CompleteChecklistItemCommand(items[4].Id), CancellationToken.None);
        Assert.True(fifthRes.IsSuccess);
        Assert.True(checklist.IsCompleted);

        publisher.Verify(p => p.Publish(
            It.Is<TaskChecklistItemToggledEvent>(e =>
                e.TaskId == task.Id &&
                e.IsCompleted &&
                e.ChecklistTitle == checklist.Title &&
                e.NotificationCode == "TASK_CHECKLIST_COMPLETED"),
            It.IsAny<CancellationToken>()), Times.Once);

        // 4. Bỏ tick 1 mục từ Checklist đã hoàn thành (5/5 -> 4/5) -> phát ĐÚNG 1 TASK_CHECKLIST_REOPENED
        publisher.Invocations.Clear();
        var reopenFromCompletedRes = await reopenHandler.Handle(new ReopenChecklistItemCommand(items[2].Id), CancellationToken.None);
        Assert.True(reopenFromCompletedRes.IsSuccess);
        Assert.False(checklist.IsCompleted);

        publisher.Verify(p => p.Publish(
            It.Is<TaskChecklistItemToggledEvent>(e =>
                e.TaskId == task.Id &&
                !e.IsCompleted &&
                e.ChecklistTitle == checklist.Title &&
                e.NotificationCode == "TASK_CHECKLIST_REOPENED"),
            It.IsAny<CancellationToken>()), Times.Once);

        // 5. Bỏ tick tiếp mục khác khi Checklist đã Incomplete (4/5 -> 3/5) -> KHÔNG phát thêm Notification
        publisher.Invocations.Clear();
        var reopenAgainRes = await reopenHandler.Handle(new ReopenChecklistItemCommand(items[3].Id), CancellationToken.None);
        Assert.True(reopenAgainRes.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ChecklistNotification_AddUpdateDeleteItem_WithoutOverallTransition_DoNotEmitNotification()
    {
        var actorId = Guid.NewGuid();
        var task = TaskItem.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Task Add/Delete Item", "", TaskType.Task, TaskPriority.Medium, actorId, null, null).Value!;
        task.ChangeStatus(TaskStatusEnum.InProgress);

        var checklist = Checklist.Create(task.Id, "CL 1").Value!;
        var itemDone = ChecklistItem.Create(checklist.Id, "Mục đã xong", 0).Value!;
        itemDone.Complete();
        var itemTodo1 = ChecklistItem.Create(checklist.Id, "Mục chưa xong 1", 1).Value!;
        var itemTodo2 = ChecklistItem.Create(checklist.Id, "Mục chưa xong 2", 2).Value!;
        var items = new List<ChecklistItem> { itemDone, itemTodo1, itemTodo2 };

        var itemRepo = new Mock<IChecklistItemRepository>();
        itemRepo.Setup(r => r.GetByChecklistIdAsync(checklist.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => items.Where(i => !i.IsDeleted).ToList());
        itemRepo.Setup(r => r.AddAsync(It.IsAny<ChecklistItem>(), It.IsAny<CancellationToken>()))
            .Callback<ChecklistItem, CancellationToken>((added, _) => items.Add(added))
            .Returns(Task.CompletedTask);
        itemRepo.Setup(r => r.GetByIdAsync(itemTodo1.Id, It.IsAny<CancellationToken>())).ReturnsAsync(itemTodo1);
        itemRepo.Setup(r => r.GetByIdAsync(itemTodo2.Id, It.IsAny<CancellationToken>())).ReturnsAsync(itemTodo2);

        var clRepo = new Mock<IChecklistRepository>();
        clRepo.Setup(r => r.GetByIdAsync(checklist.Id, It.IsAny<CancellationToken>())).ReturnsAsync(checklist);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(actorId);

        var activity = new Mock<IActivityTrail>();
        var audit = new Mock<IAuditTrail>();
        var uow = new Mock<IUnitOfWork>();
        var publisher = new Mock<IPublisher>();

        // 1. Thêm CheckItem vào Checklist chưa hoàn thành -> Không Notification, có ActivityLog
        var createHandler = new CreateChecklistItemHandler(
            itemRepo.Object, clRepo.Object, uow.Object, audit.Object, activity.Object,
            taskRepo.Object, currentUser.Object, publisher.Object);
        var createRes = await createHandler.Handle(new CreateChecklistItemCommand(checklist.Id, "Mục mới", 3), CancellationToken.None);
        Assert.True(createRes.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        // 2. Sửa CheckItem -> Không Notification, có ActivityLog
        var updateHandler = new UpdateChecklistItemHandler(
            itemRepo.Object, uow.Object, clRepo.Object, taskRepo.Object, activity.Object);
        var updateRes = await updateHandler.Handle(new UpdateChecklistItemCommand(itemTodo1.Id, "Nội dung mới"), CancellationToken.None);
        Assert.True(updateRes.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        // 3. Xóa CheckItem nhưng vẫn còn mục chưa hoàn thành (trạng thái tổng thể vẫn Incomplete) -> Không Notification
        var deleteHandler = new DeleteChecklistItemHandler(
            itemRepo.Object, clRepo.Object, uow.Object, audit.Object, activity.Object,
            taskRepo.Object, currentUser.Object, publisher.Object);
        var deleteRes = await deleteHandler.Handle(new DeleteChecklistItemCommand(itemTodo2.Id), CancellationToken.None);
        Assert.True(deleteRes.IsSuccess);
        publisher.Verify(p => p.Publish(It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);

        activity.Verify(a => a.RecordAsync(
            ActivityType.ChecklistChanged, task.Id, It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }

    // =========================================================================
    // B. Khóa toàn bộ Checklist & CheckItem khi Task Done + Mở lại sau Reopen
    // =========================================================================

    [Fact]
    public async Task TaskDoneLock_RejectsAllChecklistAndCheckItemMutations_AndAllowsAfterTaskReopen()
    {
        var actorId = Guid.NewGuid();
        var task = TaskItem.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Done Task", "", TaskType.Task, TaskPriority.High, actorId, null, null).Value!;
        task.ChangeStatus(TaskStatusEnum.Done);

        var checklist = Checklist.Create(task.Id, "Checklist Gốc").Value!;
        var undoneItem = ChecklistItem.Create(checklist.Id, "Mục chưa tick", 0).Value!;
        var doneItem = ChecklistItem.Create(checklist.Id, "Mục đã tick", 1).Value!;
        doneItem.Complete();

        var itemRepo = new Mock<IChecklistItemRepository>();
        itemRepo.Setup(r => r.GetByIdAsync(undoneItem.Id, It.IsAny<CancellationToken>())).ReturnsAsync(undoneItem);
        itemRepo.Setup(r => r.GetByIdAsync(doneItem.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doneItem);
        itemRepo.Setup(r => r.GetByChecklistIdAsync(checklist.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { undoneItem, doneItem });

        var clRepo = new Mock<IChecklistRepository>();
        clRepo.Setup(r => r.GetByIdAsync(checklist.Id, It.IsAny<CancellationToken>())).ReturnsAsync(checklist);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(actorId);

        var uow = new Mock<IUnitOfWork>();
        var audit = new Mock<IAuditTrail>();
        var activity = new Mock<IActivityTrail>();
        var publisher = new Mock<IPublisher>();

        // Tất cả 11 thao tác Checklist / CheckItem khi Task == Done đều bị từ chối với Task.ChecklistLockedWhenDone
        var r1 = await new CreateChecklistHandler(clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object, currentUser.Object)
            .Handle(new CreateChecklistCommand(task.Id, "CL Mới"), CancellationToken.None);
        Assert.True(r1.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r1.Error.Code);

        var r2 = await new UpdateChecklistHandler(clRepo.Object, uow.Object, taskRepo.Object)
            .Handle(new UpdateChecklistCommand(checklist.Id, "Đổi tên"), CancellationToken.None);
        Assert.True(r2.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r2.Error.Code);

        var r3 = await new DeleteChecklistHandler(clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object, currentUser.Object)
            .Handle(new DeleteChecklistCommand(checklist.Id), CancellationToken.None);
        Assert.True(r3.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r3.Error.Code);

        var r4 = await new CompleteChecklistHandler(clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object, currentUser.Object)
            .Handle(new CompleteChecklistCommand(checklist.Id), CancellationToken.None);
        Assert.True(r4.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r4.Error.Code);

        var r5 = await new ReopenChecklistHandler(clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object)
            .Handle(new ReopenChecklistCommand(checklist.Id), CancellationToken.None);
        Assert.True(r5.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r5.Error.Code);

        var r6 = await new CreateChecklistItemHandler(itemRepo.Object, clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object, currentUser.Object, publisher.Object)
            .Handle(new CreateChecklistItemCommand(checklist.Id, "Thêm mục", 2), CancellationToken.None);
        Assert.True(r6.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r6.Error.Code);

        var r7 = await new UpdateChecklistItemHandler(itemRepo.Object, uow.Object, clRepo.Object, taskRepo.Object, activity.Object)
            .Handle(new UpdateChecklistItemCommand(undoneItem.Id, "Sửa mục"), CancellationToken.None);
        Assert.True(r7.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r7.Error.Code);

        var r8 = await new DeleteChecklistItemHandler(itemRepo.Object, clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object, currentUser.Object, publisher.Object)
            .Handle(new DeleteChecklistItemCommand(undoneItem.Id), CancellationToken.None);
        Assert.True(r8.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r8.Error.Code);

        var r9 = await new CompleteChecklistItemHandler(itemRepo.Object, clRepo.Object, activity.Object, uow.Object, taskRepo.Object, currentUser.Object, publisher.Object)
            .Handle(new CompleteChecklistItemCommand(undoneItem.Id), CancellationToken.None);
        Assert.True(r9.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r9.Error.Code);

        var r10 = await new ReopenChecklistItemHandler(itemRepo.Object, clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object, currentUser.Object, publisher.Object)
            .Handle(new ReopenChecklistItemCommand(doneItem.Id), CancellationToken.None);
        Assert.True(r10.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r10.Error.Code);

        var r11 = await new ChangeChecklistItemOrderHandler(itemRepo.Object, uow.Object, clRepo.Object, taskRepo.Object)
            .Handle(new ChangeChecklistItemOrderCommand(undoneItem.Id, 5), CancellationToken.None);
        Assert.True(r11.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, r11.Error.Code);

        // Không có bất kỳ thay đổi DB, ActivityLog giả hay Notification giả nào được ghi
        Assert.False(checklist.IsDeleted);
        Assert.Equal("Checklist Gốc", checklist.Title);
        Assert.False(undoneItem.IsCompleted);
        Assert.True(doneItem.IsCompleted);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        activity.Verify(a => a.RecordAsync(It.IsAny<ActivityType>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
        publisher.Verify(p => p.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()), Times.Never);

        // Sau khi Reopen Task về InProgress -> thao tác Checklist & CheckItem hoạt động bình thường trở lại
        task.ChangeStatus(TaskStatusEnum.InProgress);

        var createAfterReopen = await new CreateChecklistHandler(clRepo.Object, uow.Object, audit.Object, activity.Object, taskRepo.Object, currentUser.Object)
            .Handle(new CreateChecklistCommand(task.Id, "CL Sau Reopen"), CancellationToken.None);
        Assert.True(createAfterReopen.IsSuccess);

        var tickAfterReopen = await new CompleteChecklistItemHandler(itemRepo.Object, clRepo.Object, activity.Object, uow.Object, taskRepo.Object, currentUser.Object, publisher.Object)
            .Handle(new CompleteChecklistItemCommand(undoneItem.Id), CancellationToken.None);
        Assert.True(tickAfterReopen.IsSuccess);
        Assert.True(undoneItem.IsCompleted);
    }

    // =========================================================================
    // C. AI Assistant Validation (InProgress cho phép; Done từ chối, không tự Reopen)
    // =========================================================================

    [Fact]
    public async Task AIAssistant_BreakdownTask_SucceedsWhenInProgress_AndRejectsWhenDoneWithoutAutoReopening()
    {
        var actorId = Guid.NewGuid();
        var task = TaskItem.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Triển khai API thanh toán", "Tích hợp cổng thanh toán", TaskType.Task, TaskPriority.High, actorId, null, null).Value!;
        task.ChangeStatus(TaskStatusEnum.InProgress);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var clRepo = new Mock<IChecklistRepository>();
        clRepo.Setup(r => r.GetByTaskIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Checklist>());

        var itemRepo = new Mock<IChecklistItemRepository>();
        var uow = new Mock<IUnitOfWork>();
        var gemini = new Mock<IGeminiChatService>();
        gemini.Setup(g => g.GenerateAnswerAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<List<GeminiMessage>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("- Phân tích yêu cầu\n- Thiết kế endpoint\n- Viết kiểm thử tích hợp");

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.CanAccessAsync(task.ProjectId, ProjectAction.View, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var activity = new Mock<IActivityTrail>();

        var handler = new BreakdownTaskCommandHandler(
            taskRepo.Object, clRepo.Object, itemRepo.Object, uow.Object,
            gemini.Object, access.Object, new Mock<ILogger<BreakdownTaskCommandHandler>>().Object,
            activity.Object);

        // 1. Khi Task đang InProgress -> AI thêm Checklist & CheckItem thành công
        var okRes = await handler.Handle(new BreakdownTaskCommand(task.Id, AutoApply: true), CancellationToken.None);
        Assert.True(okRes.IsSuccess);
        Assert.Equal(3, okRes.Value.Items.Count);
        Assert.NotNull(okRes.Value.ChecklistId);
        clRepo.Verify(r => r.AddAsync(It.IsAny<Checklist>(), It.IsAny<CancellationToken>()), Times.Once);
        itemRepo.Verify(r => r.AddAsync(It.IsAny<ChecklistItem>(), It.IsAny<CancellationToken>()), Times.Exactly(3));

        // 2. Khi Task đã Done -> cả AutoApply = false lẫn AutoApply = true đều bị từ chối rõ ràng, KHÔNG tự Reopen Task
        clRepo.Invocations.Clear();
        itemRepo.Invocations.Clear();
        uow.Invocations.Clear();
        gemini.Invocations.Clear();
        task.ChangeStatus(TaskStatusEnum.Done);

        var previewBlocked = await handler.Handle(new BreakdownTaskCommand(task.Id, AutoApply: false), CancellationToken.None);
        Assert.True(previewBlocked.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, previewBlocked.Error.Code);
        Assert.Contains("mở lại", previewBlocked.Error.Description, StringComparison.OrdinalIgnoreCase);

        var applyBlocked = await handler.Handle(new BreakdownTaskCommand(task.Id, AutoApply: true), CancellationToken.None);
        Assert.True(applyBlocked.IsFailure);
        Assert.Equal(ChecklistTaskGuard.LockedWhenDoneCode, applyBlocked.Error.Code);

        Assert.Equal(TaskStatusEnum.Done, task.Status);
        gemini.Verify(g => g.GenerateAnswerAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<List<GeminiMessage>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        clRepo.Verify(r => r.AddAsync(It.IsAny<Checklist>(), It.IsAny<CancellationToken>()), Times.Never);
        itemRepo.Verify(r => r.AddAsync(It.IsAny<ChecklistItem>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // =========================================================================
    // D. Review -> Done không ép 100% Checklist hoàn thành
    // =========================================================================

    [Fact]
    public async Task MoveTask_ReviewToDone_SucceedsForNoChecklist_EmptyChecklist_IncompleteChecklist_AndCompletedChecklist()
    {
        var managerId = Guid.NewGuid();
        var project = Project.Create(
            "PRJ1", "Project Review Done", "Desc", Guid.NewGuid(), managerId,
            DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start();
        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var reviewCol = KanbanColumn.Create(board.Id, "Review", ColumnType.Review, 2).Value!;
        var doneCol = KanbanColumn.Create(board.Id, "Done", ColumnType.Done, 3).Value!;

        async Task<(Result Result, Mock<IActivityTrail> Activity, Mock<IPublisher> Publisher, TaskItem Task)> RunReviewToDoneAsync(
            IReadOnlyList<Checklist> checklists)
        {
            var task = TaskItem.Create(project.Id, board.Id, reviewCol.Id, "Task Nghiệm Thu", "", TaskType.Task, TaskPriority.Medium, managerId, null, null).Value!;
            task.ChangeStatus(TaskStatusEnum.Review);

            var taskRepo = new Mock<ITaskItemRepository>();
            taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
            taskRepo.Setup(r => r.GetSubtasksAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskItem>());
            taskRepo.Setup(r => r.ReorderAsync(doneCol.Id, task.Id, It.IsAny<int>(), It.IsAny<TaskStatusEnum>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid colId, Guid _, int pos, TaskStatusEnum newSt, CancellationToken _) =>
                {
                    task.MoveToColumn(colId, pos, newSt);
                    return task;
                });

            var clRepo = new Mock<IChecklistRepository>();
            clRepo.Setup(r => r.GetByTaskIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(checklists);

            var depRepo = new Mock<ITaskDependencyRepository>();
            depRepo.Setup(r => r.GetPredecessorsAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<TaskDependency>());

            var projRepo = new Mock<IProjectRepository>();
            projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

            var access = new Mock<IProjectAccessService>();
            access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Success());
            access.Setup(a => a.IsProjectManagerAsync(project.Id, managerId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            var wip = new Mock<IWipLimitChecker>();
            wip.Setup(w => w.EnsureCanAddAsync(doneCol, 1, task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

            var colRepo = new Mock<IKanbanColumnRepository>();
            colRepo.Setup(c => c.GetByIdAsync(doneCol.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doneCol);

            var currentUser = new Mock<ICurrentUser>();
            currentUser.SetupGet(u => u.UserId).Returns(managerId);
            currentUser.SetupGet(u => u.IsAdmin).Returns(false);

            var activity = new Mock<IActivityTrail>();
            var publisher = new Mock<IPublisher>();

            var handler = new MoveTaskCommandHandler(
                taskRepo.Object, clRepo.Object, depRepo.Object, projRepo.Object, access.Object, wip.Object,
                new Mock<IAuditTrail>().Object, activity.Object, colRepo.Object, new Mock<IUnitOfWork>().Object,
                currentUser.Object, publisher.Object, Options.Create(new TaskRulesOptions()));

            var res = await handler.Handle(new MoveTaskCommand(task.Id, doneCol.Id, 0), CancellationToken.None);
            return (res, activity, publisher, task);
        }

        // 1. Task không có Checklist -> Review -> Done thành công
        var caseNoChecklist = await RunReviewToDoneAsync(Array.Empty<Checklist>());
        Assert.True(caseNoChecklist.Result.IsSuccess);
        Assert.Equal(TaskStatusEnum.Done, caseNoChecklist.Task.Status);

        // 2. Task có Checklist rỗng (0 CheckItem) -> Review -> Done thành công, Checklist rỗng không bị ép Completed
        var emptyChecklist = Checklist.Create(Guid.NewGuid(), "Checklist Rỗng").Value!;
        var caseEmptyChecklist = await RunReviewToDoneAsync(new[] { emptyChecklist });
        Assert.True(caseEmptyChecklist.Result.IsSuccess);
        Assert.False(emptyChecklist.IsCompleted);

        // 3. Task có Checklist còn 2 CheckItem chưa hoàn thành -> Review -> Done thành công, giữ nguyên trạng thái CheckItem
        var partialChecklist = Checklist.Create(Guid.NewGuid(), "Checklist Đang Làm").Value!;
        var item1 = ChecklistItem.Create(partialChecklist.Id, "Mục 1 đã xong", 0).Value!;
        item1.Complete();
        var item2 = ChecklistItem.Create(partialChecklist.Id, "Mục 2 chưa xong", 1).Value!;
        var item3 = ChecklistItem.Create(partialChecklist.Id, "Mục 3 chưa xong", 2).Value!;
        AttachItemsToChecklist(partialChecklist, item1, item2, item3);

        var caseIncomplete = await RunReviewToDoneAsync(new[] { partialChecklist });
        Assert.True(caseIncomplete.Result.IsSuccess);
        Assert.Equal(TaskStatusEnum.Done, caseIncomplete.Task.Status);
        Assert.True(item1.IsCompleted);
        Assert.False(item2.IsCompleted); // KHÔNG tự động tick CheckItem còn lại
        Assert.False(item3.IsCompleted);
        Assert.False(partialChecklist.IsCompleted); // KHÔNG tự động đánh dấu Checklist hoàn thành

        // ActivityLog ghi nhận rõ còn 2 mục checklist chưa hoàn thành
        caseIncomplete.Activity.Verify(a => a.RecordAsync(
            ActivityType.TaskMoved,
            caseIncomplete.Task.Id,
            It.IsAny<string>(),
            It.Is<string?>(desc => desc != null && desc.Contains("còn 2 mục checklist chưa hoàn thành")),
            It.IsAny<CancellationToken>()), Times.Once);

        // Không phát TASK_CHECKLIST_COMPLETED giả, vẫn phát TaskCompletedEvent (duyệt hoàn thành) như bình thường
        caseIncomplete.Publisher.Verify(p => p.Publish(
            It.IsAny<TaskChecklistItemToggledEvent>(), It.IsAny<CancellationToken>()), Times.Never);
        caseIncomplete.Publisher.Verify(p => p.Publish(
            It.Is<TaskCompletedEvent>(e => e.TaskId == caseIncomplete.Task.Id && e.IsApproved),
            It.IsAny<CancellationToken>()), Times.Once);

        // 4. Task có Checklist 100% CheckItem hoàn thành -> Review -> Done thành công
        var fullChecklist = Checklist.Create(Guid.NewGuid(), "Checklist Hoàn Tất").Value!;
        var fullItem = ChecklistItem.Create(fullChecklist.Id, "Mục duy nhất", 0).Value!;
        fullItem.Complete();
        fullChecklist.Complete();
        AttachItemsToChecklist(fullChecklist, fullItem);

        var caseFull = await RunReviewToDoneAsync(new[] { fullChecklist });
        Assert.True(caseFull.Result.IsSuccess);
        Assert.True(fullChecklist.IsCompleted);
    }
}
