using System.Security.Claims;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;
using EnterpriseTaskManagement.Application.Handle.Department.command.UpdateMemberRole;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateEmployee;
using EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Handle.Project.Command.DeleteProject;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Audit;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class Phase1AuthorizationRemediationTests
{
    private static ApplicationDbContext CreateInMemoryDb(ICurrentUser currentUser)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"phase1-auth-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUser);
    }

    private static User CreateUser(string username, string email)
    {
        return User.Register(
            Username.Create(username).Value!,
            Email.Create(email).Value!,
            PasswordCredential.Create("test-hash", "test"),
            "Test",
            "User",
            Domain.Enums.IdentityEnum.Gender.Male).Value!;
    }

    [Fact]
    public async Task DeputyHead_CannotChangeDepartmentMemberRole()
    {
        var deputyUserId = Guid.NewGuid();
        var memberUserId = Guid.NewGuid();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(deputyUserId);
        currentUser.SetupGet(x => x.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);

        var dept = Department.Create("DEP01", "Phòng Kỹ thuật", "Mô tả", true).Value!;
        var deputyMember = DepartmentMember.Create(dept.Id, deputyUserId, DepartmentMemberRole.DeputyHead).Value!;
        var targetMember = DepartmentMember.Create(dept.Id, memberUserId, DepartmentMemberRole.Member).Value!;

        db.Departments.Add(dept);
        db.DepartmentMembers.AddRange(deputyMember, targetMember);
        await db.SaveChangesAsync();

        var accessService = new DepartmentAccessService(db, currentUser.Object);
        var memberRepo = new Mock<IDepartmentMemberRepository>();
        memberRepo.Setup(x => x.GetMemberAsync(dept.Id, memberUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetMember);

        var handler = new UpdateDepartmentMemberRoleCommandHandler(
            memberRepo.Object,
            accessService,
            new Mock<IUnitOfWork>().Object,
            new Mock<IAuditTrail>().Object);

        var result = await handler.Handle(
            new UpdateDepartmentMemberRoleCommand(dept.Id, memberUserId, DepartmentMemberRole.Head),
            CancellationToken.None);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public async Task DeputyHead_CannotDeleteOrArchiveProject_EvenIfAssignedAsProjectManager()
    {
        var user = CreateUser("deputy", "deputy@example.test");
        var deputyUserId = user.Id;

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(deputyUserId);
        currentUser.SetupGet(x => x.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);

        var dept = Department.Create("DEP01", "Phòng Kỹ thuật", "Mô tả", true).Value!;
        var pos = Position.Create("PM", "Quản lý dự án", "Mô tả").Value!;
        var emp = EmployeeProfile.Create(deputyUserId, "EMP01", "Phó Phòng", "deputy@example.test", dept.Id, pos.Id).Value!;
        var deptDeputy = DepartmentMember.Create(dept.Id, deputyUserId, DepartmentMemberRole.DeputyHead).Value!;

        var project = Project.Create(
            "PRJ01",
            "Dự án Test",
            "Mô tả",
            dept.Id,
            deputyUserId,
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(10),
            ProjectPriority.Medium).Value!;
        var pmMember = ProjectMember.Create(project.Id, emp.Id, ProjectMemberRole.ProjectManager).Value!;

        db.Users.Add(user);
        db.Departments.Add(dept);
        db.Positions.Add(pos);
        db.EmployeeProfiles.Add(emp);
        db.DepartmentMembers.Add(deptDeputy);
        db.Projects.Add(project);
        db.ProjectMembers.Add(pmMember);
        await db.SaveChangesAsync();

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(x => x.GetByUsernameWithRolesAndPermissionsAsync("deputy", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        userRepo.Setup(x => x.GetByIdAsync(deputyUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.Name, "deputy"),
                new Claim("sub", deputyUserId.ToString())
            },
            "TestAuth"));

        var permissionChecker = new PermissionChecker(userRepo.Object, db);
        Assert.False(await permissionChecker.HasPermissionAsync(principal, PermissionConstants.Project.Delete));
        Assert.False(await permissionChecker.HasPermissionAsync(principal, PermissionConstants.Project.Archive));
        Assert.False(await permissionChecker.HasPermissionAsync(principal, PermissionConstants.DepartmentMember.ChangeRole));

        var projectAccess = new ProjectAccessService(db, currentUser.Object);
        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(x => x.GetByIdAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);

        var deleteHandler = new DeleteProjectCommandHandler(
            projectRepo.Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            projectAccess);

        var deleteResult = await deleteHandler.Handle(new DeleteProjectCommand(project.Id), CancellationToken.None);
        Assert.True(deleteResult.IsFailure);

        var archiveHandler = new ChangeProjectStatusCommandHandler(
            projectRepo.Object,
            new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            new Mock<IPublisher>().Object,
            projectAccess);

        var archiveResult = await archiveHandler.Handle(
            new ChangeProjectStatusCommand(project.Id, "archive"),
            CancellationToken.None);
        Assert.True(archiveResult.IsFailure);
    }

    [Fact]
    public async Task ActivityLog_GetPaged_Stats_Filters_AndUnreadCount_DoNotLeakExternalProjects()
    {
        var currentUserMock = new Mock<ICurrentUser>();
        await using var db = CreateInMemoryDb(currentUserMock.Object);

        var deptA = Department.Create("DEPA", "Phòng A", "Mô tả", true).Value!;
        var deptB = Department.Create("DEPB", "Phòng B", "Mô tả", true).Value!;
        var pos = Position.Create("DEV", "Nhân viên", "Mô tả").Value!;

        var emp1UserId = Guid.NewGuid();
        var pmUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var emp1 = EmployeeProfile.Create(emp1UserId, "E01", "Nhân viên A1", "a1@example.test", deptA.Id, pos.Id).Value!;
        var pmEmp = EmployeeProfile.Create(pmUserId, "E02", "PM A", "pm@example.test", deptA.Id, pos.Id).Value!;
        var otherEmp = EmployeeProfile.Create(otherUserId, "E03", "Người Ngoài B", "b1@example.test", deptB.Id, pos.Id).Value!;

        var projA = Project.Create("PRJA", "Dự án A", "Mô tả", deptA.Id, pmUserId, DateTime.UtcNow, DateTime.UtcNow.AddDays(5), ProjectPriority.Medium).Value!;
        var projB = Project.Create("PRJB", "Dự án B", "Mô tả", deptB.Id, otherUserId, DateTime.UtcNow, DateTime.UtcNow.AddDays(5), ProjectPriority.Medium).Value!;

        var memberA1 = ProjectMember.Create(projA.Id, emp1.Id, ProjectMemberRole.Developer).Value!;
        var memberPm = ProjectMember.Create(projA.Id, pmEmp.Id, ProjectMemberRole.ProjectManager).Value!;
        var memberB1 = ProjectMember.Create(projB.Id, otherEmp.Id, ProjectMemberRole.ProjectManager).Value!;

        var boardA = KanbanBoard.Create(projA.Id, "Board A", "").Value!;
        var boardB = KanbanBoard.Create(projB.Id, "Board B", "").Value!;
        var colA = KanbanColumn.Create(boardA.Id, "Todo", ColumnType.Todo, 0).Value!;
        var colB = KanbanColumn.Create(boardB.Id, "Todo", ColumnType.Todo, 0).Value!;

        var taskA1 = TaskItem.Create(projA.Id, boardA.Id, colA.Id, "Task A1", "", TaskType.Task, TaskPriority.Medium, pmUserId, DateTime.UtcNow, DateTime.UtcNow.AddDays(5)).Value!;
        var taskB1 = TaskItem.Create(projB.Id, boardB.Id, colB.Id, "Task B1", "", TaskType.Task, TaskPriority.Medium, otherUserId, DateTime.UtcNow, DateTime.UtcNow.AddDays(5)).Value!;
        var assignA1 = TaskAssignment.Create(taskA1.Id, emp1.Id, pmUserId).Value!;

        var beforeSeedUtc = DateTime.UtcNow.AddSeconds(-5);
        var logProjA = ActivityLog.Create(pmUserId, pmEmp.Id, ActivityType.ProjectUpdated, projA.Id, "Cập nhật A", "Mô tả A").Value!;
        var logTaskA1 = ActivityLog.Create(pmUserId, pmEmp.Id, ActivityType.TaskUpdated, taskA1.Id, "Cập nhật Task A1", "Mô tả Task A1").Value!;
        var logSelfA1 = ActivityLog.Create(emp1UserId, emp1.Id, ActivityType.TaskUpdated, taskA1.Id, "Self A1", "Tự sửa A1").Value!;
        var logTaskB1 = ActivityLog.Create(otherUserId, otherEmp.Id, ActivityType.TaskUpdated, taskB1.Id, "Cập nhật Task B1", "Mô tả Task B1").Value!;
        var logProjB = ActivityLog.Create(otherUserId, otherEmp.Id, ActivityType.ProjectUpdated, projB.Id, "Cập nhật B", "Mô tả B").Value!;

        db.Departments.AddRange(deptA, deptB);
        db.Positions.Add(pos);
        db.EmployeeProfiles.AddRange(emp1, pmEmp, otherEmp);
        db.Projects.AddRange(projA, projB);
        db.ProjectMembers.AddRange(memberA1, memberPm, memberB1);
        db.KanbanBoards.AddRange(boardA, boardB);
        db.KanbanColumns.AddRange(colA, colB);
        db.TaskItems.AddRange(taskA1, taskB1);
        db.TaskAssignments.Add(assignA1);
        db.ActivityLogs.AddRange(logProjA, logTaskA1, logSelfA1, logTaskB1, logProjB);
        await db.SaveChangesAsync();

        var afterSeedUtc = DateTime.UtcNow.AddSeconds(5);

        currentUserMock.SetupGet(x => x.UserId).Returns(emp1UserId);
        currentUserMock.SetupGet(x => x.EmployeeId).Returns(emp1.Id);
        currentUserMock.SetupGet(x => x.IsAdmin).Returns(false);

        var projectAccess = new ProjectAccessService(db, currentUserMock.Object);
        var repo = new ActivityLogRepository(db, projectAccess, currentUserMock.Object);

        var page = await repo.GetPagedAsync(1, 50, null, null, null, null, null, "CreatedAt", "desc");
        var ids = page.Items.Select(x => x.Id).ToHashSet();
        Assert.Contains(logProjA.Id, ids);
        Assert.Contains(logTaskA1.Id, ids);
        Assert.Contains(logSelfA1.Id, ids);
        Assert.DoesNotContain(logTaskB1.Id, ids);
        Assert.DoesNotContain(logProjB.Id, ids);

        var stats = await repo.GetStatsAsync(beforeSeedUtc, afterSeedUtc);
        Assert.Equal(3, stats.Total);

        var filters = await repo.GetFilterOptionsAsync();
        Assert.DoesNotContain(filters.Employees, e => e.Id == otherEmp.Id);

        var unread = await repo.GetUnreadCountAsync(beforeSeedUtc);
        Assert.Equal(2, unread.Count);
    }

    [Fact]
    public async Task AssigningHead_DoesNotChangePosition_AndPositionDoesNotGrantProjectPermissions()
    {
        var user = CreateUser("custompos", "custompos@example.test");
        var headUserId = user.Id;

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(headUserId);
        currentUser.SetupGet(x => x.IsAdmin).Returns(true);

        await using var db = CreateInMemoryDb(currentUser.Object);

        var dept = Department.Create("DEP01", "Phòng Kỹ thuật", "Mô tả", true).Value!;
        var customPos = Position.Create("TECH_LEAD_CUSTOM", "Trưởng nhóm kỹ thuật", "Mô tả").Value!;
        var mgrNamedPos = Position.Create("MANAGER", "Quản lý", "Mô tả").Value!;

        var profile = EmployeeProfile.Create(
            headUserId,
            "EMP100",
            "Nhân sự A",
            "custompos@example.test",
            dept.Id,
            customPos.Id).Value!;

        var member = DepartmentMember.Create(dept.Id, headUserId, DepartmentMemberRole.Member).Value!;

        db.Users.Add(user);
        db.Departments.Add(dept);
        db.Positions.AddRange(customPos, mgrNamedPos);
        db.EmployeeProfiles.Add(profile);
        db.DepartmentMembers.Add(member);
        await db.SaveChangesAsync();

        var accessService = new DepartmentAccessService(db, currentUser.Object);
        var memberRepo = new Mock<IDepartmentMemberRepository>();
        memberRepo.Setup(x => x.GetMemberAsync(dept.Id, headUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);
        memberRepo.Setup(x => x.GetMembersByDepartmentIdAsync(dept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DepartmentMember> { member });

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(x => x.GetByUserIdAsync(headUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);
        empRepo.Setup(x => x.GetByIdForUpdateAsync(profile.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(profile);

        var handler = new UpdateDepartmentMemberRoleCommandHandler(
            memberRepo.Object,
            accessService,
            new Mock<IUnitOfWork>().Object,
            new Mock<IAuditTrail>().Object,
            employeeProfileRepository: empRepo.Object);

        var result = await handler.Handle(
            new UpdateDepartmentMemberRoleCommand(dept.Id, headUserId, DepartmentMemberRole.Head),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(DepartmentMemberRole.Head, member.Role);
        Assert.Equal(customPos.Id, profile.PositionId);

        // Kiểm tra ngược lại: nhân viên thường có Position tên "MANAGER" nhưng không phải Head/Deputy/PM
        // thì KHÔNG được suy quyền PROJECT.CREATE hay quyền tạo dự án trong phòng ban.
        var regularUser = CreateUser("regularmgrpos", "regular@example.test");
        var regularEmp = EmployeeProfile.Create(
            regularUser.Id,
            "EMP101",
            "Nhân viên mang Position MANAGER",
            "regular@example.test",
            dept.Id,
            mgrNamedPos.Id).Value!;
        var regularMember = DepartmentMember.Create(dept.Id, regularUser.Id, DepartmentMemberRole.Member).Value!;

        db.Users.Add(regularUser);
        db.EmployeeProfiles.Add(regularEmp);
        db.DepartmentMembers.Add(regularMember);
        await db.SaveChangesAsync();

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(x => x.GetByUsernameWithRolesAndPermissionsAsync("regularmgrpos", It.IsAny<CancellationToken>()))
            .ReturnsAsync(regularUser);
        userRepo.Setup(x => x.GetByIdAsync(regularUser.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(regularUser);

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.Name, "regularmgrpos"),
                new Claim("sub", regularUser.Id.ToString())
            },
            "TestAuth"));

        var permissionChecker = new PermissionChecker(userRepo.Object, db);
        Assert.False(await permissionChecker.HasPermissionAsync(principal, PermissionConstants.Project.Create));
        Assert.False(await permissionChecker.HasPermissionAsync(principal, PermissionConstants.Project.Update));

        var projectAccess = new ProjectAccessService(db, currentUser.Object);
        Assert.False(await projectAccess.CanCreateProjectInDepartmentAsync(regularUser.Id, dept.Id));
    }

    [Fact]
    public async Task DeputyHead_CanUpdateMemberPosition_ButCannotUpdateDepartmentHeadPosition()
    {
        var deputyUser = CreateUser("deputy_pos", "deputy.pos@gmail.com");
        var headUser = CreateUser("head_pos", "head.pos@gmail.com");
        var memberUser = CreateUser("member_pos", "member.pos@gmail.com");
        deputyUser.ActivateAsAdminCreatedAccount();
        headUser.ActivateAsAdminCreatedAccount();
        memberUser.ActivateAsAdminCreatedAccount();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(deputyUser.Id);
        currentUser.SetupGet(x => x.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);

        var dept = Department.Create("DEP_POS", "Phòng Nhân Sự", "Mô tả", true).Value!;
        dept.SetManager(headUser.Id);

        var staffPos = Position.Create("STAFF_POS", "Nhân viên", "Nhân viên").Value!;
        var seniorPos = Position.Create("SENIOR_POS", "Chuyên viên", "Chuyên viên").Value!;

        var deputyProfile = EmployeeProfile.Create(deputyUser.Id, "EMP201", "Phó phòng", "deputy.pos@gmail.com", dept.Id, staffPos.Id).Value!;
        var headProfile = EmployeeProfile.Create(headUser.Id, "EMP202", "Trưởng phòng", "head.pos@gmail.com", dept.Id, staffPos.Id).Value!;
        var memberProfile = EmployeeProfile.Create(memberUser.Id, "EMP203", "Thành viên", "member.pos@gmail.com", dept.Id, staffPos.Id).Value!;

        db.Users.AddRange(deputyUser, headUser, memberUser);
        db.Departments.Add(dept);
        db.Positions.AddRange(staffPos, seniorPos);
        db.EmployeeProfiles.AddRange(deputyProfile, headProfile, memberProfile);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(dept.Id, headUser.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(dept.Id, deputyUser.Id, DepartmentMemberRole.DeputyHead).Value!,
            DepartmentMember.Create(dept.Id, memberUser.Id, DepartmentMemberRole.Member).Value!);
        await db.SaveChangesAsync();

        var empRepo = new EmployeeProfileRepository(db);
        var userRepo = new UserRepository(db, NullLogger<UserRepository>.Instance);
        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(x => x.GetByIdAsync(dept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dept);
        deptRepo.Setup(x => x.GetPagedAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, object>>?>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Department> { dept });
        var memberRepo = new DepartmentMemberRepository(db);
        var posRepo = new PositionRepository(db);
        var sessionRepo = new Mock<IUserSessionRepository>();

        var handler = new UpdateEmployeeCommandHandler(
            empRepo,
            userRepo,
            deptRepo.Object,
            memberRepo,
            posRepo,
            new Mock<IAuditTrail>().Object,
            new UnitOfWork(db),
            currentUser.Object,
            sessionRepo.Object);

        // 1. Phó phòng đổi Position cho Thành viên thường cùng phòng -> Thành công
        var updateMemberRes = await handler.Handle(
            new UpdateEmployeeCommand
            {
                EmployeeId = memberProfile.Id,
                EmployeeCode = memberProfile.EmployeeCode,
                FullName = memberProfile.FullName,
                Email = memberProfile.Email,
                DepartmentId = dept.Id,
                PositionId = seniorPos.Id,
                JoinedDate = memberProfile.JoinedDate,
                IsActive = true
            },
            CancellationToken.None);

        Assert.True(updateMemberRes.IsSuccess);
        Assert.Equal(seniorPos.Id, memberProfile.PositionId);

        // 2. Phó phòng cố đổi Position cho Trưởng phòng -> Bị chặn 403
        var updateHeadRes = await handler.Handle(
            new UpdateEmployeeCommand
            {
                EmployeeId = headProfile.Id,
                EmployeeCode = headProfile.EmployeeCode,
                FullName = headProfile.FullName,
                Email = headProfile.Email,
                DepartmentId = dept.Id,
                PositionId = seniorPos.Id,
                JoinedDate = headProfile.JoinedDate,
                IsActive = true
            },
            CancellationToken.None);

        Assert.True(updateHeadRes.IsFailure);
        Assert.Equal("Employee.CannotModifyDepartmentHead", updateHeadRes.Error.Code);
        Assert.Equal(staffPos.Id, headProfile.PositionId);
    }
}
