using EnterpriseTaskManagement.API.Common.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectDetail;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberRemovalCheck;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Command.DeleteAttachment;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAllAttachments;
using EnterpriseTaskManagement.Application.Handle.Tasks.AttachmentTask.Queries.GetAttachments;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Queries.GetComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetAllTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

/// <summary>
/// Bộ kiểm thử 7 kịch bản bắt buộc chuẩn hóa luồng XÓA THÀNH VIÊN KHỎI DỰ ÁN (MH EPM).
/// </summary>
public sealed class ProjectMemberRemovalStandardizationTests
{
    private static ApplicationDbContext CreateDb(ICurrentUser currentUser)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_std_member_removal_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUser);
    }

    private static User CreateTestUser(string username, string email, string firstName, string lastName)
    {
        var user = User.Register(
            Username.Create(username).Value!,
            Email.Create(email).Value!,
            PasswordCredential.Create("HashedPwd_1234567890!", "BCrypt"),
            firstName,
            lastName,
            Gender.Male).Value!;
        user.ActivateAsAdminCreatedAccount();
        return user;
    }

    // 1. Xóa thành viên KHÔNG có task -> Soft remove (IsActive = false, lưu RemovedAt & RemovedByUserId), gửi thông báo cho người bị xóa & PM
    [Fact]
    public async Task Scenario1_RemoveMember_WithoutTasks_SoftRemovesAndRecordsAuditMetadataAndNotifications()
    {
        var pmUser = CreateTestUser("pm_s1", "pm_s1@etm.local", "Nguyễn", "Quản Lý");
        var devUser = CreateTestUser("dev_s1", "dev_s1@etm.local", "Trần", "Nhân Viên");
        var dept = Department.Create("D_S1", "Phòng Kỹ Thuật", "", true).Value!;

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(pmUser.Id);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateDb(currentUser.Object);
        db.Users.AddRange(pmUser, devUser);
        db.Departments.Add(dept);
        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmUser.Id, "EMP_PM1", "Nguyễn Quản Lý", "pm_s1@etm.local", dept.Id, Guid.NewGuid()).Value!,
            EmployeeProfile.Create(devUser.Id, "EMP_DV1", "Trần Nhân Viên", "dev_s1@etm.local", dept.Id, Guid.NewGuid()).Value!);

        var project = Project.Create("PRJ_S1", "Dự án Chuẩn Hóa 1", "", dept.Id, pmUser.Id, DateTime.UtcNow.AddDays(-3), DateTime.UtcNow.AddDays(30), ProjectPriority.High).Value!;
        project.Start(pmUser.Id);
        project.EnsureManagerMember(pmUser.Id);
        project.AddMember(devUser.Id, ProjectMemberRole.Developer);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(project.Members);
        await db.SaveChangesAsync();

        var access = new ProjectAccessService(db, currentUser.Object);
        var projectRepo = new ProjectRepository(db, access, currentUser.Object);
        var deptRepo = new DepartmentRepository(db);
        var empRepo = new EmployeeProfileRepository(db);
        var uow = new UnitOfWork(db);

        var notifMock = new Mock<INotificationService>();
        var eventHandler = new ProjectNotificationEventHandler(
            notifMock.Object,
            new Mock<IProjectNotificationRecipientResolver>().Object,
            NullLogger<ProjectNotificationEventHandler>.Instance);

        var publisher = new Mock<IPublisher>();
        publisher.Setup(p => p.Publish(It.IsAny<ProjectMemberRemovedEvent>(), It.IsAny<CancellationToken>()))
            .Returns<ProjectMemberRemovedEvent, CancellationToken>((evt, ct) => eventHandler.Handle(evt, ct));

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo,
            new TaskAssignmentRepository(db),
            new TaskItemRepository(db, access),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            uow,
            currentUser.Object,
            publisher.Object,
            employeeProfileRepository: empRepo,
            departmentRepository: deptRepo);

        var res = await handler.Handle(new RemoveProjectMemberCommand(project.Id, devUser.Id), CancellationToken.None);

        Assert.True(res.IsSuccess);

        // Bản ghi không bị xóa cứng, cập nhật đầy đủ cờ Soft Remove
        var persistedMember = await db.ProjectMembers.AsNoTracking().SingleAsync(m => m.ProjectId == project.Id && m.EmployeeId == devUser.Id);
        Assert.False(persistedMember.IsActive);
        Assert.NotNull(persistedMember.RemovedAt);
        Assert.NotNull(persistedMember.LeftDate);
        Assert.Equal(pmUser.Id, persistedMember.RemovedByUserId);

        // Gửi thông báo cho cả người bị xóa và PM
        notifMock.Verify(n => n.SendToUsersAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            NotificationType.Project,
            It.IsAny<NotificationPriority>(),
            pmUser.Id,
            It.Is<IEnumerable<Guid>>(r => r.Contains(devUser.Id)),
            null, null, null, project.Id, null, "PROJECT_MEMBER_REMOVED", null, false, It.IsAny<CancellationToken>()), Times.Once);

        notifMock.Verify(n => n.SendToUsersAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            NotificationType.Project,
            It.IsAny<NotificationPriority>(),
            pmUser.Id,
            It.Is<IEnumerable<Guid>>(r => r.Contains(pmUser.Id)),
            null, null, null, project.Id, null, "PROJECT_MEMBER_REMOVED_PM", null, false, It.IsAny<CancellationToken>()), Times.Once);
    }

    // 2. Xóa thành viên CÒN task chưa hoàn thành: từ chối nếu chưa chọn, hỗ trợ Chuyển giao (Reassign) & Bỏ gán (Unassign)
    [Fact]
    public async Task Scenario2_RemoveMember_WithIncompleteTasks_RequiresChoice_AndSupportsReassignAndUnassign()
    {
        var pmUser = CreateTestUser("pm_s2", "pm_s2@etm.local", "Lê", "PM");
        var devA = CreateTestUser("deva_s2", "deva_s2@etm.local", "Phạm", "Dev A");
        var devB = CreateTestUser("devb_s2", "devb_s2@etm.local", "Hoàng", "Dev B");
        var outsider = CreateTestUser("out_s2", "out_s2@etm.local", "Người", "Ngoài");
        var dept = Department.Create("D_S2", "Phòng Sản Phẩm", "", true).Value!;

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(pmUser.Id);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateDb(currentUser.Object);
        db.Users.AddRange(pmUser, devA, devB, outsider);
        db.Departments.Add(dept);
        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmUser.Id, "E201", "Lê PM", "pm_s2@etm.local", dept.Id, Guid.NewGuid()).Value!,
            EmployeeProfile.Create(devA.Id, "E202", "Phạm Dev A", "deva_s2@etm.local", dept.Id, Guid.NewGuid()).Value!,
            EmployeeProfile.Create(devB.Id, "E203", "Hoàng Dev B", "devb_s2@etm.local", dept.Id, Guid.NewGuid()).Value!,
            EmployeeProfile.Create(outsider.Id, "E204", "Người Ngoài", "out_s2@etm.local", dept.Id, Guid.NewGuid()).Value!);

        var project = Project.Create("PRJ_S2", "Dự án Chuẩn Hóa 2", "", dept.Id, pmUser.Id, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start(pmUser.Id);
        project.EnsureManagerMember(pmUser.Id);
        project.AddMember(devA.Id);
        project.AddMember(devB.Id);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(project.Members);

        var boardId = Guid.NewGuid();
        var colId = Guid.NewGuid();
        var taskA = TaskItem.Create(project.Id, boardId, colId, "Thiết kế API Giỏ hàng", "", TaskType.Task, TaskPriority.High, pmUser.Id, null, null).Value!;
        taskA.ChangeStatus(DomainTaskStatus.InProgress);
        var taskB = TaskItem.Create(project.Id, boardId, colId, "Viết Unit Test Thanh toán", "", TaskType.Task, TaskPriority.Medium, pmUser.Id, null, null).Value!;
        taskB.ChangeStatus(DomainTaskStatus.Todo);

        db.TaskItems.AddRange(taskA, taskB);
        db.TaskAssignments.AddRange(
            TaskAssignment.Create(taskA.Id, devA.Id, pmUser.Id).Value!,
            TaskAssignment.Create(taskB.Id, devB.Id, pmUser.Id).Value!);
        await db.SaveChangesAsync();

        var access = new ProjectAccessService(db, currentUser.Object);
        var projectRepo = new ProjectRepository(db, access, currentUser.Object);
        var taskAssignRepo = new TaskAssignmentRepository(db);
        var taskItemRepo = new TaskItemRepository(db, access);
        var uow = new UnitOfWork(db);

        // 2.0. API Pre-check trả đúng số lượng task chưa xong = 1 và gợi ý PM
        var checkHandler = new GetProjectMemberRemovalCheckQueryHandler(projectRepo, taskAssignRepo, taskItemRepo, currentUser.Object);
        var checkRes = await checkHandler.Handle(new GetProjectMemberRemovalCheckQuery(project.Id, devA.Id), CancellationToken.None);
        Assert.True(checkRes.IsSuccess);
        Assert.True(checkRes.Value!.CanRemove);
        Assert.Equal(1, checkRes.Value.IncompleteTaskCount);
        Assert.Equal(pmUser.Id, checkRes.Value.SuggestedAssigneeUserId);

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo, taskAssignRepo, taskItemRepo,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            uow, currentUser.Object, new Mock<IPublisher>().Object);

        // 2.1. Chưa chọn phương án xử lý -> bị từ chối xóa (409 Conflict)
        var noChoiceRes = await handler.Handle(new RemoveProjectMemberCommand(project.Id, devA.Id), CancellationToken.None);
        Assert.True(noChoiceRes.IsFailure);
        Assert.Equal(ErrorType.Conflict, noChoiceRes.Error.Type);
        Assert.Equal("ProjectMember.IncompleteTasksResolutionRequired", noChoiceRes.Error.Code);

        // 2.2. Chọn Reassign sang người KHÔNG thuộc dự án -> bị từ chối (400 Validation)
        var invalidTargetRes = await handler.Handle(
            new RemoveProjectMemberCommand(project.Id, devA.Id, "Reassign", outsider.Id),
            CancellationToken.None);
        Assert.True(invalidTargetRes.IsFailure);
        Assert.Equal("ProjectMember.InvalidReassignTarget", invalidTargetRes.Error.Code);

        // 2.3. Chọn Reassign hợp lệ sang devB -> xóa thành công, taskA chuyển sang devB
        var reassignRes = await handler.Handle(
            new RemoveProjectMemberCommand(project.Id, devA.Id, "Reassign", devB.Id),
            CancellationToken.None);
        Assert.True(reassignRes.IsSuccess);
        Assert.Equal(1, reassignRes.Value!.ReassignedTaskCount);

        var activeTaskAAssignees = await db.TaskAssignments.AsNoTracking()
            .Where(a => a.TaskId == taskA.Id && a.IsActive)
            .Select(a => a.EmployeeId)
            .ToListAsync();
        Assert.Single(activeTaskAAssignees, devB.Id);

        // 2.4. Xóa tiếp devB với phương án Unassign -> cả taskA và taskB đều về trạng thái chưa có người thực hiện (rỗng)
        var unassignRes = await handler.Handle(
            new RemoveProjectMemberCommand(project.Id, devB.Id, "Unassign"),
            CancellationToken.None);
        Assert.True(unassignRes.IsSuccess);
        Assert.Equal(2, unassignRes.Value!.UnassignedTaskCount);
        Assert.Empty(await db.TaskAssignments.AsNoTracking().Where(a => a.IsActive).ToListAsync());
    }

    // 3. Không cho xóa PM và Trưởng phòng chủ quản khỏi dự án
    [Fact]
    public async Task Scenario3_RemoveMember_TargetIsProjectManagerOrDepartmentManager_IsRejected()
    {
        var adminId = Guid.NewGuid();
        var pmUser = CreateTestUser("pm_s3", "pm_s3@etm.local", "Vũ", "PM");
        var deptHeadUser = CreateTestUser("head_s3", "head_s3@etm.local", "Đặng", "Trưởng Phòng");

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(adminId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(true);

        await using var db = CreateDb(currentUser.Object);
        var dept = Department.Create("D_S3", "Phòng Hạ Tầng", "", true).Value!;
        dept.SetManager(deptHeadUser.Id);
        db.Users.AddRange(pmUser, deptHeadUser);
        db.Departments.Add(dept);
        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmUser.Id, "E301", "Vũ PM", "pm_s3@etm.local", dept.Id, Guid.NewGuid()).Value!,
            EmployeeProfile.Create(deptHeadUser.Id, "E302", "Đặng Trưởng Phòng", "head_s3@etm.local", dept.Id, Guid.NewGuid()).Value!);

        var project = Project.Create("PRJ_S3", "Dự án Chuẩn Hóa 3", "", dept.Id, pmUser.Id, DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(20), ProjectPriority.High).Value!;
        project.Start(adminId);
        project.EnsureManagerMember(pmUser.Id);
        project.AddMember(deptHeadUser.Id);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(project.Members);
        await db.SaveChangesAsync();

        var access = new ProjectAccessService(db, currentUser.Object);
        var handler = new RemoveProjectMemberCommandHandler(
            new ProjectRepository(db, access, currentUser.Object),
            new TaskAssignmentRepository(db),
            new TaskItemRepository(db, access),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(db),
            currentUser.Object,
            new Mock<IPublisher>().Object,
            employeeProfileRepository: new EmployeeProfileRepository(db),
            departmentRepository: new DepartmentRepository(db),
            departmentMemberRepository: new DepartmentMemberRepository(db));

        // 3.1. Xóa PM -> bị từ chối
        var removePmRes = await handler.Handle(new RemoveProjectMemberCommand(project.Id, pmUser.Id), CancellationToken.None);
        Assert.True(removePmRes.IsFailure);
        Assert.Equal("Project.CannotRemoveManager", removePmRes.Error.Code);

        // 3.2. Xóa Trưởng phòng chủ quản -> bị từ chối
        var removeHeadRes = await handler.Handle(new RemoveProjectMemberCommand(project.Id, deptHeadUser.Id), CancellationToken.None);
        Assert.True(removeHeadRes.IsFailure);
        Assert.Equal("Project.CannotRemoveDepartmentManager", removeHeadRes.Error.Code);
    }

    // 4 & 5. Người đã bị xóa gọi API xem/sửa Dự án, Task, Tệp, Bình luận -> nhận 403 Forbidden ngay lập tức; Admin vẫn truy cập bình thường
    [Fact]
    public async Task Scenario4And5_RemovedMemberReceives403OnProjectTaskAttachmentAndCommentApis_WhileAdminStillHasFullAccess()
    {
        var adminId = Guid.NewGuid();
        var pmUser = CreateTestUser("pm_s4", "pm_s4@etm.local", "Ngô", "PM");
        var kickedUser = CreateTestUser("kick_s4", "kick_s4@etm.local", "Bùi", "Bị Gỡ");
        var dept = Department.Create("D_S4", "Phòng Bảo Mật", "", true).Value!;

        var pmCurrentUser = new Mock<ICurrentUser>();
        pmCurrentUser.SetupGet(u => u.UserId).Returns(pmUser.Id);
        pmCurrentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateDb(pmCurrentUser.Object);
        db.Users.AddRange(pmUser, kickedUser);
        db.Departments.Add(dept);
        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmUser.Id, "E401", "Ngô PM", "pm_s4@etm.local", dept.Id, Guid.NewGuid()).Value!,
            EmployeeProfile.Create(kickedUser.Id, "E402", "Bùi Bị Gỡ", "kick_s4@etm.local", dept.Id, Guid.NewGuid()).Value!);

        var project = Project.Create("PRJ_S4", "Dự án Khóa 403", "", dept.Id, pmUser.Id, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(25), ProjectPriority.High).Value!;
        project.Start(pmUser.Id);
        project.EnsureManagerMember(pmUser.Id);
        project.AddMember(kickedUser.Id);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(project.Members);

        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var col = KanbanColumn.Create(board.Id, "Todo", EnterpriseTaskManagement.Domain.Enums.KanbanEnum.ColumnType.Todo, 0).Value!;
        var task = TaskItem.Create(project.Id, board.Id, col.Id, "Task Mật", "", TaskType.Task, TaskPriority.High, pmUser.Id, null, null).Value!;
        var attachment = TaskAttachment.Create(task.Id, "secret.pdf", "secret.pdf", "/files/secret.pdf", "application/pdf", 1024, kickedUser.Id).Value!;
        var comment = TaskComment.Create(task.Id, kickedUser.Id, "Bình luận cũ trước khi rời").Value!;

        db.KanbanBoards.Add(board);
        db.KanbanColumns.Add(col);
        db.TaskItems.Add(task);
        db.TaskAttachments.Add(attachment);
        db.TaskComments.Add(comment);
        await db.SaveChangesAsync();

        // Thực hiện gỡ kickedUser khỏi dự án
        var pmAccess = new ProjectAccessService(db, pmCurrentUser.Object);
        var removeHandler = new RemoveProjectMemberCommandHandler(
            new ProjectRepository(db, pmAccess, pmCurrentUser.Object),
            new TaskAssignmentRepository(db),
            new TaskItemRepository(db, pmAccess),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(db),
            pmCurrentUser.Object,
            new Mock<IPublisher>().Object);

        var kickRes = await removeHandler.Handle(new RemoveProjectMemberCommand(project.Id, kickedUser.Id), CancellationToken.None);
        Assert.True(kickRes.IsSuccess);

        // Giả lập tài khoản kickedUser gọi trực tiếp qua Pipeline ProjectAccessBehavior
        var kickedCurrentUser = new Mock<ICurrentUser>();
        kickedCurrentUser.SetupGet(u => u.UserId).Returns(kickedUser.Id);
        kickedCurrentUser.SetupGet(u => u.IsAdmin).Returns(false);
        var kickedAccess = new ProjectAccessService(db, kickedCurrentUser.Object);
        var audit = new Mock<IAuditTrail>().Object;

        // 4.1. Xem & sửa Dự án -> 403 Forbidden
        var viewProjBehavior = new ProjectAccessBehavior<ProjectDetailQuery, Result<ProjectDetail>>(kickedAccess, kickedCurrentUser.Object, audit);
        var viewProjRes = await viewProjBehavior.Handle(
            new ProjectDetailQuery(project.Id),
            _ => Task.FromResult(Result.Success(new ProjectDetail { Id = project.Id })),
            CancellationToken.None);
        Assert.True(viewProjRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, viewProjRes.Error.Type);

        var editProjBehavior = new ProjectAccessBehavior<UpdateProjectCommand, Result<ProjectDetail>>(kickedAccess, kickedCurrentUser.Object, audit);
        var editProjRes = await editProjBehavior.Handle(
            new UpdateProjectCommand(project.Id, "Hack", "", DateTime.UtcNow, null, ProjectPriority.Low),
            _ => Task.FromResult(Result.Success(new ProjectDetail { Id = project.Id })),
            CancellationToken.None);
        Assert.True(editProjRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, editProjRes.Error.Type);

        // 4.2. Xem & sửa Task (kể cả query lọc theo Guid? ProjectId) -> 403 Forbidden
        var viewTaskBehavior = new ProjectAccessBehavior<GetTaskDetailQuery, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var viewTaskRes = await viewTaskBehavior.Handle(
            new GetTaskDetailQuery(task.Id),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(viewTaskRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, viewTaskRes.Error.Type);

        var listTaskByProjBehavior = new ProjectAccessBehavior<GetAllTasksQuery, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var listTaskRes = await listTaskByProjBehavior.Handle(
            new GetAllTasksQuery(1, 10, null, null, project.Id, null),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(listTaskRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, listTaskRes.Error.Type);

        var editTaskBehavior = new ProjectAccessBehavior<UpdateTaskCommand, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var editTaskRes = await editTaskBehavior.Handle(
            new UpdateTaskCommand(task.Id, "Hack Task", "", TaskPriority.Low, null, null),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(editTaskRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, editTaskRes.Error.Type);

        // 4.3. Xem & xóa Tệp đính kèm (cả theo TaskId, AttachmentId và GetAllAttachmentsQuery) -> 403 Forbidden
        var viewAttBehavior = new ProjectAccessBehavior<GetTaskAttachmentsQuery, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var viewAttRes = await viewAttBehavior.Handle(
            new GetTaskAttachmentsQuery(task.Id),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(viewAttRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, viewAttRes.Error.Type);

        var listAttByTaskBehavior = new ProjectAccessBehavior<GetAllAttachmentsQuery, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var listAttRes = await listAttByTaskBehavior.Handle(
            new GetAllAttachmentsQuery(null, task.Id, null, null, null, null),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(listAttRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, listAttRes.Error.Type);

        var delAttBehavior = new ProjectAccessBehavior<DeleteAttachmentCommand, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var delAttRes = await delAttBehavior.Handle(
            new DeleteAttachmentCommand(attachment.Id),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(delAttRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, delAttRes.Error.Type);

        // 4.4. Xem & tạo Bình luận -> 403 Forbidden
        var viewCmtBehavior = new ProjectAccessBehavior<GetTaskCommentsQuery, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var viewCmtRes = await viewCmtBehavior.Handle(
            new GetTaskCommentsQuery(task.Id),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(viewCmtRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, viewCmtRes.Error.Type);

        var createCmtBehavior = new ProjectAccessBehavior<CreateCommentCommand, Result>(kickedAccess, kickedCurrentUser.Object, audit);
        var createCmtRes = await createCmtBehavior.Handle(
            new CreateCommentCommand(task.Id, kickedUser.Id, "Thử bình luận trái phép", null, null),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);
        Assert.True(createCmtRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, createCmtRes.Error.Type);

        // 5. Ngược lại: Tài khoản Admin (không nằm trong ProjectMembers) vẫn truy cập bình thường!
        var adminUserMock = new Mock<ICurrentUser>();
        adminUserMock.SetupGet(u => u.UserId).Returns(adminId);
        adminUserMock.SetupGet(u => u.IsAdmin).Returns(true);
        var adminAccess = new ProjectAccessService(db, adminUserMock.Object);

        Assert.True(await adminAccess.CanAccessAsync(project.Id, ProjectAction.View));
        var adminBehavior = new ProjectAccessBehavior<ProjectDetailQuery, Result<ProjectDetail>>(adminAccess, adminUserMock.Object, audit);
        var adminRes = await adminBehavior.Handle(
            new ProjectDetailQuery(project.Id),
            _ => Task.FromResult(Result.Success(new ProjectDetail { Id = project.Id, Name = project.Name })),
            CancellationToken.None);
        Assert.True(adminRes.IsSuccess);
    }

    // 6. Thêm lại thành viên cũ từng bị xóa -> khôi phục đúng bản ghi cũ, không tạo dòng mới
    [Fact]
    public async Task Scenario6_ReAddingRemovedMember_RestoresOriginalRecordWithoutCreatingDuplicateRow()
    {
        var pmUser = CreateTestUser("pm_s6", "pm_s6@etm.local", "Phan", "PM");
        var devUser = CreateTestUser("dev_s6", "dev_s6@etm.local", "Đỗ", "Dev");
        var dept = Department.Create("D_S6", "Phòng Core", "", true).Value!;

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(pmUser.Id);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateDb(currentUser.Object);
        var devProfile = EmployeeProfile.Create(devUser.Id, "E602", "Đỗ Dev", "dev_s6@etm.local", dept.Id, Guid.NewGuid()).Value!;
        db.Users.AddRange(pmUser, devUser);
        db.Departments.Add(dept);
        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmUser.Id, "E601", "Phan PM", "pm_s6@etm.local", dept.Id, Guid.NewGuid()).Value!,
            devProfile);

        var project = Project.Create("PRJ_S6", "Dự án Khôi Phục", "", dept.Id, pmUser.Id, DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(20), ProjectPriority.Medium).Value!;
        project.Start(pmUser.Id);
        project.EnsureManagerMember(pmUser.Id);
        project.AddMember(devUser.Id);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(project.Members);
        await db.SaveChangesAsync();

        var originalMemberId = db.ProjectMembers.Single(m => m.ProjectId == project.Id && m.EmployeeId == devUser.Id).Id;

        var access = new ProjectAccessService(db, currentUser.Object);
        var projectRepo = new ProjectRepository(db, access, currentUser.Object);
        var uow = new UnitOfWork(db);

        // Xóa thành viên lần 1
        var removeHandler = new RemoveProjectMemberCommandHandler(
            projectRepo, new TaskAssignmentRepository(db), new TaskItemRepository(db, access),
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            uow, currentUser.Object, new Mock<IPublisher>().Object);
        Assert.True((await removeHandler.Handle(new RemoveProjectMemberCommand(project.Id, devUser.Id), CancellationToken.None)).IsSuccess);

        // Thêm lại thành viên đó
        var userRepoMock = new Mock<IUserRepository>();
        userRepoMock.Setup(r => r.GetByIdAsync(devUser.Id, It.IsAny<CancellationToken>())).ReturnsAsync(devUser);
        var empRepoMock = new Mock<IEmployeeProfileRepository>();
        empRepoMock.Setup(r => r.GetByUserIdAsync(devUser.Id, It.IsAny<CancellationToken>())).ReturnsAsync(devProfile);

        var addHandler = new AddProjectMemberCommandHandler(
            projectRepo, userRepoMock.Object, empRepoMock.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            uow, currentUser.Object, new Mock<IPublisher>().Object);

        var reAddRes = await addHandler.Handle(new AddProjectMemberCommand(project.Id, devUser.Id), CancellationToken.None);
        Assert.True(reAddRes.IsSuccess);

        var memberRows = await db.ProjectMembers.AsNoTracking().Where(m => m.ProjectId == project.Id && m.EmployeeId == devUser.Id).ToListAsync();
        var restored = Assert.Single(memberRows);
        Assert.Equal(originalMemberId, restored.Id);
        Assert.True(restored.IsActive);
        Assert.Null(restored.RemovedAt);
        Assert.Null(restored.RemovedByUserId);
        Assert.Null(restored.LeftDate);
    }

    // 7. Task ĐÃ hoàn thành (Done): giữ nguyên người thực hiện để lưu lịch sử báo cáo & đánh dấu IsFormerMember = true
    [Fact]
    public async Task Scenario7_CompletedTasksKeepOriginalAssignee_AndExposeIsFormerMemberFlag()
    {
        var pmUser = CreateTestUser("pm_s7", "pm_s7@etm.local", "Lý", "PM");
        var devUser = CreateTestUser("dev_s7", "dev_s7@etm.local", "Trịnh", "Cựu Thành Viên");
        var dept = Department.Create("D_S7", "Phòng Lịch Sử", "", true).Value!;

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(pmUser.Id);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateDb(currentUser.Object);
        db.Users.AddRange(pmUser, devUser);
        db.Departments.Add(dept);
        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmUser.Id, "E701", "Lý PM", "pm_s7@etm.local", dept.Id, Guid.NewGuid()).Value!,
            EmployeeProfile.Create(devUser.Id, "E702", "Trịnh Cựu Thành Viên", "dev_s7@etm.local", dept.Id, Guid.NewGuid()).Value!);

        var project = Project.Create("PRJ_S7", "Dự án Lịch Sử Done", "", dept.Id, pmUser.Id, DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(20), ProjectPriority.Medium).Value!;
        project.Start(pmUser.Id);
        project.EnsureManagerMember(pmUser.Id);
        project.AddMember(devUser.Id);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(project.Members);

        var board = KanbanBoard.Create(project.Id, "Main", "").Value!;
        var todoCol = KanbanColumn.Create(board.Id, "Todo", EnterpriseTaskManagement.Domain.Enums.KanbanEnum.ColumnType.Todo, 0).Value!;
        var doneCol = KanbanColumn.Create(board.Id, "Done", EnterpriseTaskManagement.Domain.Enums.KanbanEnum.ColumnType.Done, 3).Value!;

        var doneTask = TaskItem.Create(project.Id, board.Id, doneCol.Id, "Task Đã Nghiệm Thu Xong", "", TaskType.Task, TaskPriority.High, pmUser.Id, null, null).Value!;
        doneTask.ChangeStatus(DomainTaskStatus.Done);

        var inProgressTask = TaskItem.Create(project.Id, board.Id, todoCol.Id, "Task Đang Làm Dở", "", TaskType.Task, TaskPriority.Medium, pmUser.Id, null, null).Value!;
        inProgressTask.ChangeStatus(DomainTaskStatus.InProgress);

        db.KanbanBoards.Add(board);
        db.KanbanColumns.AddRange(todoCol, doneCol);
        db.TaskItems.AddRange(doneTask, inProgressTask);
        db.TaskAssignments.AddRange(
            TaskAssignment.Create(doneTask.Id, devUser.Id, pmUser.Id).Value!,
            TaskAssignment.Create(inProgressTask.Id, devUser.Id, pmUser.Id).Value!);
        await db.SaveChangesAsync();

        var access = new ProjectAccessService(db, currentUser.Object);
        var projectRepo = new ProjectRepository(db, access, currentUser.Object);
        var taskItemRepo = new TaskItemRepository(db, access);
        var kanbanRepo = new KanbanBoardRepository(db);

        // Xóa devUser khỏi dự án với lựa chọn Unassign cho task chưa xong
        var removeHandler = new RemoveProjectMemberCommandHandler(
            projectRepo, new TaskAssignmentRepository(db), taskItemRepo,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new UnitOfWork(db), currentUser.Object, new Mock<IPublisher>().Object);

        var res = await removeHandler.Handle(new RemoveProjectMemberCommand(project.Id, devUser.Id, "Unassign"), CancellationToken.None);
        Assert.True(res.IsSuccess);
        Assert.Equal(1, res.Value!.UnassignedTaskCount);
        Assert.Equal(1, res.Value.PreservedCompletedTaskCount);

        // Kiểm tra trên danh sách công việc & bảng Kanban:
        // - Task chưa xong đã về rỗng Assignee
        // - Task Done vẫn giữ nguyên "Trịnh Cựu Thành Viên" kèm cờ IsFormerMember = true!
        var pagedTasks = await taskItemRepo.GetAllTasksAsync(1, 10, null, null, project.Id, null, "CreatedAt", "desc");
        var inProgCard = pagedTasks.Items.Single(t => t.Id == inProgressTask.Id);
        Assert.Empty(inProgCard.Assignees);

        var doneCard = pagedTasks.Items.Single(t => t.Id == doneTask.Id);
        var preservedAssignee = Assert.Single(doneCard.Assignees);
        Assert.Equal(devUser.Id, preservedAssignee.Id);
        Assert.Equal("Trịnh Cựu Thành Viên", preservedAssignee.FullName);
        Assert.True(preservedAssignee.IsFormerMember);

        var boardDetail = await kanbanRepo.GetBoardDetailAsync(project.Id, board.Id);
        var kanbanDoneCard = boardDetail!.Columns.SelectMany(c => c.Tasks).Single(t => t.Id == doneTask.Id);
        var kanbanAssignee = Assert.Single(kanbanDoneCard.Assignees);
        Assert.True(kanbanAssignee.IsFormerMember);

        // Trong khi đó danh sách thành viên active của dự án không còn liệt kê devUser
        var activeProjectMembers = await projectRepo.GetMembersByProjectIdAsync(project.Id);
        Assert.DoesNotContain(activeProjectMembers, m => m.EmployeeId == devUser.Id);
    }
}
