using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectManager;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.Comment.Command.CreateComment;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.AssignTaskLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.AssignTaskLabel;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Repositories.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class UnifiedPermissionMatrixTests
{
    private sealed record MatrixFixture(
        ApplicationDbContext Db,
        Department Dept,
        User DeptHeadUser,
        User PmUser,
        User AssigneeUser,
        User BystanderUser,
        User ViewerUser,
        Project Project,
        KanbanBoard Board,
        KanbanColumn TodoCol,
        KanbanColumn InProgressCol,
        TaskItem AssignedTask,
        TaskItem UnassignedTask,
        Label ProjectLabel);

    private static ICurrentUser CurrentUserOf(Guid userId, bool isAdmin = false)
    {
        var mock = new Mock<ICurrentUser>();
        mock.Setup(u => u.UserId).Returns(userId);
        mock.Setup(u => u.IsAdmin).Returns(isAdmin);
        return mock.Object;
    }

    private static User CreateActiveUser(string username, string email, string first, string last)
    {
        var user = User.Register(
            Username.Create(username).Value!,
            Email.Create(email).Value!,
            PasswordCredential.Create("hash", "PBKDF2-SHA256"),
            first,
            last,
            Gender.Male).Value!;
        user.ActivateAsAdminCreatedAccount();
        return user;
    }

    private static MatrixFixture BuildFixture()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"UnifiedMatrix_{Guid.NewGuid()}")
            .Options;
        var db = new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);

        var dept = Department.Create("ENG", "Phòng Kỹ thuật", "Kỹ thuật", true).Value!;
        db.Departments.Add(dept);

        var posHead = Position.Create("DEPT_HEAD", "Trưởng phòng", "Quản lý phòng ban").Value!;
        var posStaff = Position.Create("STAFF", "Chuyên viên", "Nhân viên chính thức").Value!;
        db.Positions.AddRange(posHead, posStaff);

        var deptHead = CreateActiveUser("head_eng", "head@company.vn", "Anh", "Truong Phong");
        var pm = CreateActiveUser("pm_eng", "pm@company.vn", "Binh", "Quan Ly Du An");
        var assignee = CreateActiveUser("emp_lan", "lan@company.vn", "Lan", "Nhan Vien");
        var bystander = CreateActiveUser("emp_nam", "nam@company.vn", "Nam", "Dong Nghiep");
        var viewer = CreateActiveUser("viewer_1", "viewer@company.vn", "Chi", "Xem");
        db.Users.AddRange(deptHead, pm, assignee, bystander, viewer);

        var pHead = EmployeeProfile.Create(deptHead.Id, "NV01", "Anh Trưởng Phòng", "head@company.vn", dept.Id, posHead.Id).Value!;
        var pPm = EmployeeProfile.Create(pm.Id, "NV02", "Bình PM", "pm@company.vn", dept.Id, posStaff.Id).Value!;
        var pAssignee = EmployeeProfile.Create(assignee.Id, "NV03", "Lan Nhân Viên", "lan@company.vn", dept.Id, posStaff.Id).Value!;
        var pBystander = EmployeeProfile.Create(bystander.Id, "NV04", "Nam Đồng Nghiệp", "nam@company.vn", dept.Id, posStaff.Id).Value!;
        var pViewer = EmployeeProfile.Create(viewer.Id, "NV05", "Chi Chỉ Xem", "viewer@company.vn", dept.Id, posStaff.Id).Value!;
        db.EmployeeProfiles.AddRange(pHead, pPm, pAssignee, pBystander, pViewer);

        dept.SetManager(deptHead.Id);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(dept.Id, deptHead.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(dept.Id, pm.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(dept.Id, assignee.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(dept.Id, bystander.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(dept.Id, viewer.Id, DepartmentMemberRole.Member).Value!);

        var project = Project.Create("PRJ-U1", "Dự án Chuẩn hóa", "Mô tả", dept.Id, pm.Id, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(30), ProjectPriority.High).Value!;
        project.Start(deptHead.Id);
        db.Projects.Add(project);

        db.ProjectMembers.AddRange(
            ProjectMember.Create(project.Id, pm.Id, ProjectMemberRole.ProjectManager).Value!,
            ProjectMember.Create(project.Id, deptHead.Id, ProjectMemberRole.Developer).Value!,
            ProjectMember.Create(project.Id, assignee.Id, ProjectMemberRole.Developer).Value!,
            ProjectMember.Create(project.Id, bystander.Id, ProjectMemberRole.Developer).Value!,
            ProjectMember.Create(project.Id, viewer.Id, ProjectMemberRole.Viewer).Value!);

        var board = KanbanBoard.Create(project.Id, "Bảng chính", "Kanban").Value!;
        db.KanbanBoards.Add(board);
        var todoCol = KanbanColumn.Create(board.Id, "Cần làm", ColumnType.Todo, 0).Value!;
        var inProgressCol = KanbanColumn.Create(board.Id, "Đang thực hiện", ColumnType.InProgress, 1).Value!;
        db.KanbanColumns.AddRange(todoCol, inProgressCol);

        var assignedTask = TaskItem.Create(project.Id, board.Id, todoCol.Id, "Việc đã giao cho Lan", "Mô tả", TaskType.Task, TaskPriority.Medium, pm.Id, null, null).Value!;
        var unassignedTask = TaskItem.Create(project.Id, board.Id, todoCol.Id, "Việc chưa phân công", "Mô tả", TaskType.Task, TaskPriority.Medium, pm.Id, null, null).Value!;
        db.TaskItems.AddRange(assignedTask, unassignedTask);
        db.TaskAssignments.Add(TaskAssignment.Create(assignedTask.Id, assignee.Id, pm.Id).Value!);

        var label = Label.Create(project.Id, "Ưu tiên", "#ef4444", "Nhãn test").Value!;
        db.Labels.Add(label);

        db.SaveChanges();
        db.ChangeTracker.Clear();
        return new MatrixFixture(db, dept, deptHead, pm, assignee, bystander, viewer, project, board, todoCol, inProgressCol, assignedTask, unassignedTask, label);
    }

    [Fact]
    public async Task ChangeProjectManager_AllowedForDepartmentHead_BlockedForRegularPm()
    {
        var fx = BuildFixture();

        // 1. PM thường (không phải Trưởng phòng/Admin) không được tự chuyển quyền PM
        var pmCurrent = CurrentUserOf(fx.PmUser.Id);
        var pmAccess = new ProjectAccessService(fx.Db, pmCurrent);
        var pmHandler = new ChangeProjectManagerCommandHandler(
            new ProjectRepository(fx.Db, pmAccess, pmCurrent),
            new UserRepository(fx.Db, new Mock<ILogger<UserRepository>>().Object),
            new EmployeeProfileRepository(fx.Db),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(fx.Db),
            pmCurrent,
            new Mock<IPublisher>().Object,
            pmAccess);

        var pmAttempt = await pmHandler.Handle(new ChangeProjectManagerCommand(fx.Project.Id, fx.AssigneeUser.Id), CancellationToken.None);
        Assert.True(pmAttempt.IsFailure);
        Assert.Equal(ErrorType.Forbidden, pmAttempt.Error.Type);

        // 2. Trưởng phòng chủ quản được phép đổi PM sang nhân viên chính thức trong phòng
        var headCurrent = CurrentUserOf(fx.DeptHeadUser.Id);
        var headAccess = new ProjectAccessService(fx.Db, headCurrent);
        var headHandler = new ChangeProjectManagerCommandHandler(
            new ProjectRepository(fx.Db, headAccess, headCurrent),
            new UserRepository(fx.Db, new Mock<ILogger<UserRepository>>().Object),
            new EmployeeProfileRepository(fx.Db),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(fx.Db),
            headCurrent,
            new Mock<IPublisher>().Object,
            headAccess);

        var headAttempt = await headHandler.Handle(new ChangeProjectManagerCommand(fx.Project.Id, fx.AssigneeUser.Id), CancellationToken.None);
        Assert.True(headAttempt.IsSuccess, $"{headAttempt.Error.Code}: {headAttempt.Error.Description}");
        var updatedProject = await fx.Db.Projects.AsNoTracking().FirstAsync(p => p.Id == fx.Project.Id);
        Assert.Equal(fx.AssigneeUser.Id, updatedProject.ManagerId);
    }

    [Fact]
    public async Task BystanderEmployee_CannotAssignSelfToAssignedOrUnassignedTask_CannotMoveOrChecklistOrLabel_CanComment()
    {
        var fx = BuildFixture();
        var current = CurrentUserOf(fx.BystanderUser.Id);
        var access = new ProjectAccessService(fx.Db, current);
        var taskRepo = new TaskItemRepository(fx.Db, access);
        var projectRepo = new ProjectRepository(fx.Db, access, current);
        var uow = new UnitOfWork(fx.Db);

        // 1. Không được tự gán mình vào việc đã giao cho người khác
        var assignHandler = new AssignTaskCommandHandler(
            taskRepo,
            new TaskAssignmentRepository(fx.Db),
            projectRepo,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            uow,
            current,
            new Mock<IPublisher>().Object,
            access,
            new TaskAssignmentGuard(fx.Db, access));

        var assignAssignedRes = await assignHandler.Handle(
            new AssignTaskCommand(fx.AssignedTask.Id, new[] { fx.AssigneeUser.Id, fx.BystanderUser.Id }),
            CancellationToken.None);
        Assert.True(assignAssignedRes.IsFailure);
        Assert.Equal("Task.AssignForbidden", assignAssignedRes.Error.Code);

        // 2. Không được tự nhận (gán mình) vào việc đang "Chưa phân công"
        var assignUnassignedRes = await assignHandler.Handle(
            new AssignTaskCommand(fx.UnassignedTask.Id, new[] { fx.BystanderUser.Id }),
            CancellationToken.None);
        Assert.True(assignUnassignedRes.IsFailure);
        Assert.Equal("Task.AssignForbidden", assignUnassignedRes.Error.Code);

        // 3. Không được kéo cột việc của người khác
        var moveHandler = new MoveTaskCommandHandler(
            taskRepo,
            new ChecklistRepository(fx.Db),
            new TaskDependencyRepository(fx.Db),
            projectRepo,
            access,
            new WipLimitChecker(taskRepo),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new KanbanColumnRepository(fx.Db),
            uow,
            current,
            new Mock<IPublisher>().Object);

        var moveRes = await moveHandler.Handle(
            new MoveTaskCommand(fx.AssignedTask.Id, fx.InProgressCol.Id, 0),
            CancellationToken.None);
        Assert.True(moveRes.IsFailure);
        Assert.Equal("Task.MoveForbidden", moveRes.Error.Code);

        // 4. Không được tạo Checklist trên việc của người khác
        var checklistHandler = new CreateChecklistHandler(
            new ChecklistRepository(fx.Db),
            uow,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            taskRepo,
            current,
            access);

        var checklistRes = await checklistHandler.Handle(
            new CreateChecklistCommand(fx.AssignedTask.Id, "Phá checklist"),
            CancellationToken.None);
        Assert.True(checklistRes.IsFailure);
        Assert.Equal("Task.ExecutionForbidden", checklistRes.Error.Code);

        // 5. Không được gắn Nhãn trên việc của người khác
        var labelHandler = new AssignTaskLabelHandler(
            taskRepo,
            new Mock<IActivityTrail>().Object,
            new LabelRepository(fx.Db),
            new TaskLabelRepository(fx.Db),
            uow,
            current,
            access);

        var labelRes = await labelHandler.Handle(
            new AssignTaskLabelCommand(fx.AssignedTask.Id, fx.ProjectLabel.Id),
            CancellationToken.None);
        Assert.True(labelRes.IsFailure);
        Assert.Equal("Task.ExecutionForbidden", labelRes.Error.Code);

        // 6. Vẫn được Bình luận trao đổi trong công việc
        var commentHandler = new CreateCommentHandler(
            new TaskCommentRepository(fx.Db),
            new Mock<IActivityTrail>().Object,
            uow,
            new Mock<IPublisher>().Object,
            taskRepo,
            current,
            access);

        var commentRes = await commentHandler.Handle(
            new CreateCommentCommand(fx.AssignedTask.Id, fx.BystanderUser.Id, "Góp ý hỗ trợ đồng nghiệp", null, null),
            CancellationToken.None);
        Assert.True(commentRes.IsSuccess);
    }

    [Fact]
    public async Task Assignee_CanMoveChecklistAndLabel_CannotChangeAssignees()
    {
        var fx = BuildFixture();
        var current = CurrentUserOf(fx.AssigneeUser.Id);
        var access = new ProjectAccessService(fx.Db, current);
        var taskRepo = new TaskItemRepository(fx.Db, access);
        var projectRepo = new ProjectRepository(fx.Db, access, current);
        var uow = new UnitOfWork(fx.Db);

        // 1. Assignee KHÔNG được tự thêm người khác vào việc PM giao cho mình
        var assignHandler = new AssignTaskCommandHandler(
            taskRepo,
            new TaskAssignmentRepository(fx.Db),
            projectRepo,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            uow,
            current,
            new Mock<IPublisher>().Object,
            access,
            new TaskAssignmentGuard(fx.Db, access));

        var assignRes = await assignHandler.Handle(
            new AssignTaskCommand(fx.AssignedTask.Id, new[] { fx.AssigneeUser.Id, fx.BystanderUser.Id }),
            CancellationToken.None);
        Assert.True(assignRes.IsFailure);
        Assert.Equal("Task.AssignForbidden", assignRes.Error.Code);

        // 2. Assignee ĐƯỢC kéo cột việc của mình sang Đang thực hiện
        var moveHandler = new MoveTaskCommandHandler(
            taskRepo,
            new ChecklistRepository(fx.Db),
            new TaskDependencyRepository(fx.Db),
            projectRepo,
            access,
            new WipLimitChecker(taskRepo),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new KanbanColumnRepository(fx.Db),
            uow,
            current,
            new Mock<IPublisher>().Object);

        var moveRes = await moveHandler.Handle(
            new MoveTaskCommand(fx.AssignedTask.Id, fx.InProgressCol.Id, 0),
            CancellationToken.None);
        Assert.True(moveRes.IsSuccess, $"{moveRes.Error.Code}: {moveRes.Error.Description}");

        // 3. Assignee ĐƯỢC tạo Checklist và gắn Nhãn
        var checklistRes = await new CreateChecklistHandler(
            new ChecklistRepository(fx.Db),
            uow,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            taskRepo,
            current,
            access).Handle(new CreateChecklistCommand(fx.AssignedTask.Id, "Các bước thực hiện"), CancellationToken.None);
        Assert.True(checklistRes.IsSuccess);

        var labelRes = await new AssignTaskLabelHandler(
            taskRepo,
            new Mock<IActivityTrail>().Object,
            new LabelRepository(fx.Db),
            new TaskLabelRepository(fx.Db),
            uow,
            current,
            access).Handle(new AssignTaskLabelCommand(fx.AssignedTask.Id, fx.ProjectLabel.Id), CancellationToken.None);
        Assert.True(labelRes.IsSuccess);
    }

    [Fact]
    public async Task Viewer_IsBlockedFromMoveChecklistLabelAndComment()
    {
        var fx = BuildFixture();
        var current = CurrentUserOf(fx.ViewerUser.Id);
        var access = new ProjectAccessService(fx.Db, current);
        var taskRepo = new TaskItemRepository(fx.Db, access);
        var projectRepo = new ProjectRepository(fx.Db, access, current);
        var uow = new UnitOfWork(fx.Db);

        var moveRes = await new MoveTaskCommandHandler(
            taskRepo,
            new ChecklistRepository(fx.Db),
            new TaskDependencyRepository(fx.Db),
            projectRepo,
            access,
            new WipLimitChecker(taskRepo),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new KanbanColumnRepository(fx.Db),
            uow,
            current,
            new Mock<IPublisher>().Object).Handle(new MoveTaskCommand(fx.AssignedTask.Id, fx.InProgressCol.Id, 0), CancellationToken.None);
        Assert.True(moveRes.IsFailure);
        Assert.Equal("Task.ViewerForbidden", moveRes.Error.Code);

        var commentRes = await new CreateCommentHandler(
            new TaskCommentRepository(fx.Db),
            new Mock<IActivityTrail>().Object,
            uow,
            new Mock<IPublisher>().Object,
            taskRepo,
            current,
            access).Handle(new CreateCommentCommand(fx.AssignedTask.Id, fx.ViewerUser.Id, "Viewer bình luận", null, null), CancellationToken.None);
        Assert.True(commentRes.IsFailure);
        Assert.Equal("Task.ViewerForbidden", commentRes.Error.Code);
    }

    [Fact]
    public async Task ChangeProjectManager_AllowsCrossDepartmentProjectMember_BlocksViewerAndKeepsPmAuthority()
    {
        var fx = BuildFixture();

        // Tạo phòng ban khác + 1 nhân viên chính thức thuộc phòng ban khác nhưng đã được thêm vào dự án
        var otherDept = Department.Create("MKT", "Phòng Marketing", "Marketing", true).Value!;
        var posStaff = await fx.Db.Positions.FirstAsync(p => p.Code == "STAFF");
        var crossDeptUser = CreateActiveUser("cross_pm", "cross_pm@company.vn", "Huy", "Lien Phong Ban");
        fx.Db.Departments.Add(otherDept);
        fx.Db.Users.Add(crossDeptUser);
        fx.Db.EmployeeProfiles.Add(
            EmployeeProfile.Create(crossDeptUser.Id, "NV99", "Huy Liên Phòng Ban", "cross_pm@company.vn", otherDept.Id, posStaff.Id).Value!);
        fx.Db.ProjectMembers.Add(
            ProjectMember.Create(fx.Project.Id, crossDeptUser.Id, ProjectMemberRole.Developer).Value!);
        await fx.Db.SaveChangesAsync();
        fx.Db.ChangeTracker.Clear();

        var headCurrent = CurrentUserOf(fx.DeptHeadUser.Id);
        var headAccess = new ProjectAccessService(fx.Db, headCurrent);
        var headHandler = new ChangeProjectManagerCommandHandler(
            new ProjectRepository(fx.Db, headAccess, headCurrent),
            new UserRepository(fx.Db, new Mock<ILogger<UserRepository>>().Object),
            new EmployeeProfileRepository(fx.Db),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(fx.Db),
            headCurrent,
            new Mock<IPublisher>().Object,
            headAccess);

        // 1. Chuyển giao PM cho thành viên khác phòng ban đang tham gia dự án -> Thành công
        var crossRes = await headHandler.Handle(new ChangeProjectManagerCommand(fx.Project.Id, crossDeptUser.Id), CancellationToken.None);
        Assert.True(crossRes.IsSuccess, $"{crossRes.Error.Code}: {crossRes.Error.Description}");

        // 2. Sau khi chuyển giao, PM mới khác phòng ban vẫn được công nhận là PM hợp lệ của dự án
        var newPmAccess = new ProjectAccessService(fx.Db, CurrentUserOf(crossDeptUser.Id));
        Assert.True(await newPmAccess.IsProjectManagerValidAsync(fx.Project.Id));
        Assert.True(await newPmAccess.IsProjectManagerAsync(fx.Project.Id, crossDeptUser.Id));

        // 3. Thành viên có vai trò Chỉ xem (Viewer) trong dự án -> bị chặn không cho làm PM
        var viewerOtherDept = CreateActiveUser("viewer_other", "viewer_other@company.vn", "Xem", "Khac Phong");
        fx.Db.Users.Add(viewerOtherDept);
        fx.Db.EmployeeProfiles.Add(
            EmployeeProfile.Create(viewerOtherDept.Id, "NV98", "Xem Khác Phòng", "viewer_other@company.vn", otherDept.Id, posStaff.Id).Value!);
        fx.Db.ProjectMembers.Add(
            ProjectMember.Create(fx.Project.Id, viewerOtherDept.Id, ProjectMemberRole.Viewer).Value!);
        await fx.Db.SaveChangesAsync();

        var viewerRes = await headHandler.Handle(new ChangeProjectManagerCommand(fx.Project.Id, viewerOtherDept.Id), CancellationToken.None);
        Assert.True(viewerRes.IsFailure);
        Assert.Equal("Project.InvalidManager", viewerRes.Error.Code);
    }
}
