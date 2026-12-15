using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.CreateLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.DeleteLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.UpdateLabelCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.CreateLabel;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.DeleteLabel;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.UpdateLabel;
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

public sealed class LabelAndAssignmentGovernanceTests
{
    private sealed record TestFixture(
        ApplicationDbContext Db,
        Department DeptA,
        Department DeptB,
        User PmUser,
        User DeptHeadAUser,
        User DeptHeadBUser,
        User Employee1User,
        User Employee2User,
        User ViewerUser,
        Project ProjectA,
        KanbanBoard Board,
        KanbanColumn TodoCol);

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"LabelAssign_{Guid.NewGuid()}")
            .Options;
        return new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    private static User CreateActiveUser(string username, string email, string firstName, string lastName)
    {
        var user = User.Register(
            Username.Create(username).Value!,
            Email.Create(email).Value!,
            PasswordCredential.Create("hash", "PBKDF2-SHA256"),
            firstName,
            lastName,
            Gender.Male).Value!;
        user.ActivateAsAdminCreatedAccount();
        return user;
    }

    private static TestFixture BuildFixture()
    {
        var db = CreateDb();
        var deptA = Department.Create("KDA", "Kinh doanh A", "Phong A", true).Value!;
        var deptB = Department.Create("KDB", "Kinh doanh B", "Phong B", true).Value!;
        db.Departments.AddRange(deptA, deptB);

        var posMgr = Position.Create("MANAGER", "Trưởng phòng", "Quản lý").Value!;
        var posStaff = Position.Create("STAFF", "Nhân viên", "Nhân viên").Value!;
        db.Positions.AddRange(posMgr, posStaff);

        var pmUser = CreateActiveUser("pm_a", "pm_a@company.vn", "Minh", "Quan Ly");
        var headAUser = CreateActiveUser("heada", "heada@company.vn", "Lan", "Truong Phong A");
        var headBUser = CreateActiveUser("headb", "headb@company.vn", "Hung", "Truong Phong B");
        var emp1User = CreateActiveUser("emp1", "emp1@company.vn", "An", "Nhan Vien 1");
        var emp2User = CreateActiveUser("emp2", "emp2@company.vn", "Binh", "Nhan Vien 2");
        var viewerUser = CreateActiveUser("viewer1", "viewer1@company.vn", "Chi", "Chi Xem");
        db.Users.AddRange(pmUser, headAUser, headBUser, emp1User, emp2User, viewerUser);

        var epPm = EmployeeProfile.Create(pmUser.Id, "NV001", "Quan Ly Minh", "pm_a@company.vn", deptA.Id, posMgr.Id).Value!;
        var epHeadA = EmployeeProfile.Create(headAUser.Id, "NV002", "Truong Phong Lan", "heada@company.vn", deptA.Id, posMgr.Id).Value!;
        var epHeadB = EmployeeProfile.Create(headBUser.Id, "NV003", "Truong Phong Hung", "headb@company.vn", deptB.Id, posMgr.Id).Value!;
        var epEmp1 = EmployeeProfile.Create(emp1User.Id, "NV004", "Nhan Vien An", "emp1@company.vn", deptA.Id, posStaff.Id).Value!;
        var epEmp2 = EmployeeProfile.Create(emp2User.Id, "NV005", "Nhan Vien Binh", "emp2@company.vn", deptA.Id, posStaff.Id).Value!;
        var epViewer = EmployeeProfile.Create(viewerUser.Id, "NV006", "Chi Xem", "viewer1@company.vn", deptA.Id, posStaff.Id).Value!;
        db.EmployeeProfiles.AddRange(epPm, epHeadA, epHeadB, epEmp1, epEmp2, epViewer);

        deptA.SetManager(headAUser.Id);
        deptB.SetManager(headBUser.Id);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(deptA.Id, headAUser.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(deptB.Id, headBUser.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(deptA.Id, pmUser.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(deptA.Id, emp1User.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(deptA.Id, emp2User.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(deptA.Id, viewerUser.Id, DepartmentMemberRole.Member).Value!);

        var project = Project.Create(
            "PRJ-01",
            "Dự án phòng A",
            "Mô tả",
            deptA.Id,
            pmUser.Id,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(30),
            ProjectPriority.Medium).Value!;
        project.Start();
        db.Projects.Add(project);

        db.ProjectMembers.AddRange(
            ProjectMember.Create(project.Id, pmUser.Id, ProjectMemberRole.ProjectManager).Value!,
            ProjectMember.Create(project.Id, headAUser.Id, ProjectMemberRole.Developer).Value!,
            ProjectMember.Create(project.Id, emp1User.Id, ProjectMemberRole.Developer).Value!,
            ProjectMember.Create(project.Id, emp2User.Id, ProjectMemberRole.Developer).Value!,
            ProjectMember.Create(project.Id, viewerUser.Id, ProjectMemberRole.Viewer).Value!);

        var board = KanbanBoard.Create(project.Id, "Bảng công việc chính", "").Value!;
        db.KanbanBoards.Add(board);
        var todoCol = KanbanColumn.Create(board.Id, "Cần làm", ColumnType.Todo, 0).Value!;
        db.KanbanColumns.Add(todoCol);

        db.SaveChanges();
        return new TestFixture(db, deptA, deptB, pmUser, headAUser, headBUser, emp1User, emp2User, viewerUser, project, board, todoCol);
    }

    private static ICurrentUser CurrentUserOf(Guid userId, bool isAdmin = false)
    {
        var mock = new Mock<ICurrentUser>();
        mock.SetupGet(u => u.UserId).Returns(userId);
        mock.SetupGet(u => u.IsAdmin).Returns(isAdmin);
        return mock.Object;
    }

    [Fact]
    public async Task Viewer_CannotCreateLabel_AndCannotBeAssigned()
    {
        var fx = BuildFixture();
        var access = new ProjectAccessService(fx.Db, CurrentUserOf(fx.ViewerUser.Id));
        var guard = new TaskAssignmentGuard(fx.Db, access);

        var labelRepo = new LabelRepository(fx.Db);
        var uow = new UnitOfWork(fx.Db);

        // 1. Viewer bị chặn tạo nhãn
        var createLabelHandler = new CreateLabelHandler(labelRepo, uow, CurrentUserOf(fx.ViewerUser.Id), access);
        var labelRes = await createLabelHandler.Handle(
            new CreateLabelCommand(fx.ProjectA.Id, "Khẩn", "#ff0000", null),
            CancellationToken.None);

        Assert.True(labelRes.IsFailure);
        Assert.Equal("Label.ViewerForbidden", labelRes.Error.Code);

        // 2. Không ai được giao việc cho Viewer (kể cả PM)
        var pmAccess = new ProjectAccessService(fx.Db, CurrentUserOf(fx.PmUser.Id));
        var pmGuard = new TaskAssignmentGuard(fx.Db, pmAccess);
        var assignCheck = await pmGuard.ValidateAddAssigneesAsync(
            fx.ProjectA.Id,
            fx.PmUser.Id,
            actorIsAdmin: false,
            new[] { fx.ViewerUser.Id });

        Assert.True(assignCheck.IsFailure);
        Assert.Equal("Task.ViewerCannotBeAssigned", assignCheck.Error.Code);
    }

    [Fact]
    public async Task Employee_CanCreateLabel_ButCannotUpdateOrDelete_AndKanbanReturnsColor()
    {
        var fx = BuildFixture();
        var empAccess = new ProjectAccessService(fx.Db, CurrentUserOf(fx.Employee1User.Id));
        var labelRepo = new LabelRepository(fx.Db);
        var uow = new UnitOfWork(fx.Db);

        // 1. Employee tạo nhãn thành công
        var createHandler = new CreateLabelHandler(labelRepo, uow, CurrentUserOf(fx.Employee1User.Id), empAccess);
        var createRes = await createHandler.Handle(
            new CreateLabelCommand(fx.ProjectA.Id, "  Kế toán  ", "#16a34a", null),
            CancellationToken.None);

        Assert.True(createRes.IsSuccess);
        var labelId = createRes.Value;

        // Trùng tên (không phân biệt hoa thường / khoảng trắng) báo lỗi tiếng Việt
        var dupRes = await createHandler.Handle(
            new CreateLabelCommand(fx.ProjectA.Id, "kế toán", "#000000", null),
            CancellationToken.None);
        Assert.True(dupRes.IsFailure);
        Assert.Equal("Nhãn này đã tồn tại trong dự án.", dupRes.Error.Description);

        // 2. Employee không được sửa hoặc xóa nhãn dùng chung
        var updateHandler = new UpdateLabelHandler(labelRepo, uow, CurrentUserOf(fx.Employee1User.Id), empAccess);
        var updateRes = await updateHandler.Handle(
            new UpdateLabelCommand(labelId, "Đổi tên", "#ff0000", null),
            CancellationToken.None);
        Assert.True(updateRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, updateRes.Error.Type);

        var deleteHandler = new DeleteLabelHandler(labelRepo, uow, CurrentUserOf(fx.Employee1User.Id), empAccess);
        var deleteRes = await deleteHandler.Handle(
            new DeleteLabelCommand(labelId),
            CancellationToken.None);
        Assert.True(deleteRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, deleteRes.Error.Type);

        // 3. Gắn nhãn vào Task và kiểm tra KanbanBoardRepository trả { Id, Name, Color }
        var task = TaskItem.Create(
            fx.ProjectA.Id,
            fx.Board.Id,
            fx.TodoCol.Id,
            "Kiểm tra hóa đơn",
            "Mô tả",
            TaskType.Task,
            TaskPriority.Medium,
            fx.Employee1User.Id,
            null,
            null).Value!;
        fx.Db.TaskItems.Add(task);
        fx.Db.TaskLabels.Add(TaskLabel.Create(task.Id, labelId).Value!);
        await fx.Db.SaveChangesAsync();

        var boardRepo = new KanbanBoardRepository(fx.Db);
        var detail = await boardRepo.GetBoardDetailAsync(fx.ProjectA.Id, fx.Board.Id);
        Assert.NotNull(detail);
        var card = detail!.Columns.SelectMany(c => c.Tasks).Single(t => t.Id == task.Id);
        Assert.Single(card.Labels);
        Assert.Equal("Kế toán", card.Labels[0].Name);
        Assert.Equal("#16a34a", card.Labels[0].Color);
    }

    [Fact]
    public async Task Employee_CanAssignPeer_BlockedWhenAssigningPm_EvenViaDirectApi()
    {
        var fx = BuildFixture();
        var empAccess = new ProjectAccessService(fx.Db, CurrentUserOf(fx.Employee1User.Id));
        var empGuard = new TaskAssignmentGuard(fx.Db, empAccess);

        var createTaskHandler = new CreateTaskCommandHandler(
            new ProjectRepository(fx.Db, empAccess, CurrentUserOf(fx.Employee1User.Id)),
            empAccess,
            new TaskScheduleValidator(new TaskItemRepository(fx.Db, empAccess), new TaskDependencyRepository(fx.Db)),
            new WipLimitChecker(new TaskItemRepository(fx.Db, empAccess)),
            new KanbanBoardRepository(fx.Db),
            new KanbanColumnRepository(fx.Db),
            new TaskItemRepository(fx.Db, empAccess),
            new UnitOfWork(fx.Db),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<ILogger<CreateTaskCommandHandler>>().Object,
            CurrentUserOf(fx.Employee1User.Id),
            new Mock<IPublisher>().Object,
            new LabelRepository(fx.Db),
            empGuard);

        // 1. Employee giao cho đồng nghiệp ngang cấp (Employee2) -> Thành công
        var peerCmd = new CreateTaskCommand(
            fx.ProjectA.Id,
            fx.Board.Id,
            fx.TodoCol.Id,
            "Việc giao đồng nghiệp",
            "Mô tả",
            TaskType.Task,
            TaskPriority.Medium,
            null,
            null,
            0,
            0,
            new[] { fx.Employee2User.Id });

        var peerResult = await createTaskHandler.Handle(peerCmd, CancellationToken.None);
        Assert.True(peerResult.IsSuccess);

        // 2. Employee cố giao thẳng cho PM -> Bị chặn
        var pmCmd = new CreateTaskCommand(
            fx.ProjectA.Id,
            fx.Board.Id,
            fx.TodoCol.Id,
            "Việc giao lên PM",
            "Mô tả",
            TaskType.Task,
            TaskPriority.Medium,
            null,
            null,
            0,
            0,
            new[] { fx.PmUser.Id });

        var pmResult = await createTaskHandler.Handle(pmCmd, CancellationToken.None);
        Assert.True(pmResult.IsFailure);
        Assert.Equal("Task.CannotAssignSupervisor", pmResult.Error.Code);
    }

    [Fact]
    public async Task Employee_SavingTaskWithExistingDepartmentHead_Succeeds_AndCannotRemoveThem()
    {
        var fx = BuildFixture();
        // Employee1 tạo công việc (Reporter), Trưởng phòng được PM thêm vào trước đó
        var task = TaskItem.Create(
            fx.ProjectA.Id,
            fx.Board.Id,
            fx.TodoCol.Id,
            "Công việc có Trưởng phòng",
            "Mô tả",
            TaskType.Task,
            TaskPriority.High,
            fx.Employee1User.Id,
            null,
            null).Value!;
        fx.Db.TaskItems.Add(task);
        fx.Db.TaskAssignments.Add(TaskAssignment.Create(task.Id, fx.DeptHeadAUser.Id, fx.PmUser.Id).Value!);
        await fx.Db.SaveChangesAsync();

        var empAccess = new ProjectAccessService(fx.Db, CurrentUserOf(fx.Employee1User.Id));
        var empGuard = new TaskAssignmentGuard(fx.Db, empAccess);
        var assignHandler = new AssignTaskCommandHandler(
            new TaskItemRepository(fx.Db, empAccess),
            new TaskAssignmentRepository(fx.Db),
            new ProjectRepository(fx.Db, empAccess, CurrentUserOf(fx.Employee1User.Id)),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(fx.Db),
            CurrentUserOf(fx.Employee1User.Id),
            new Mock<IPublisher>().Object,
            empAccess,
            empGuard);

        // 1. Giữ nguyên Trưởng phòng -> Không lỗi
        var keepRes = await assignHandler.Handle(
            new AssignTaskCommand(task.Id, new[] { fx.DeptHeadAUser.Id }),
            CancellationToken.None);
        Assert.True(keepRes.IsSuccess);

        // 2. Giữ Trưởng phòng + thêm chính mình -> Thành công
        var addSelfRes = await assignHandler.Handle(
            new AssignTaskCommand(task.Id, new[] { fx.DeptHeadAUser.Id, fx.Employee1User.Id }),
            CancellationToken.None);
        Assert.True(addSelfRes.IsSuccess);

        // 3. Cố gỡ Trưởng phòng -> Bị chặn
        var removeHeadRes = await assignHandler.Handle(
            new AssignTaskCommand(task.Id, new[] { fx.Employee1User.Id }),
            CancellationToken.None);
        Assert.True(removeHeadRes.IsFailure);
        Assert.Equal("Task.CannotRemoveAssignee", removeHeadRes.Error.Code);

        // 4. Tự gỡ chính mình -> Thành công
        var removeSelfRes = await assignHandler.Handle(
            new AssignTaskCommand(task.Id, new[] { fx.DeptHeadAUser.Id }),
            CancellationToken.None);
        Assert.True(removeSelfRes.IsSuccess);
    }

    [Fact]
    public async Task OtherDepartmentHead_HasNoProjectManagerRights_OnProjectA()
    {
        var fx = BuildFixture();
        var otherHeadAccess = new ProjectAccessService(fx.Db, CurrentUserOf(fx.DeptHeadBUser.Id));

        // Trưởng phòng B KHÔNG có quyền quản lý dự án thuộc phòng A
        Assert.False(await otherHeadAccess.IsProjectManagerAsync(fx.ProjectA.Id, fx.DeptHeadBUser.Id));
        // Trưởng phòng A CÓ quyền quản lý dự án thuộc phòng A
        Assert.True(await otherHeadAccess.IsProjectManagerAsync(fx.ProjectA.Id, fx.DeptHeadAUser.Id));
    }
}
