using EnterpriseTaskManagement.API.Common.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.DeleteProject;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.RestoreProject;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.RestoreTask;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace EnterpriseTaskManagement.Tests;

public sealed class RecycleBinAndMethodAProjectFlowTests
{
    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"RecycleBin_MethodA_{Guid.NewGuid()}")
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

    private static ICurrentUser CurrentUserOf(Guid userId, bool isAdmin = false)
    {
        var mock = new Mock<ICurrentUser>();
        mock.SetupGet(u => u.UserId).Returns(userId);
        mock.SetupGet(u => u.IsAdmin).Returns(isAdmin);
        return mock.Object;
    }

    [Fact]
    public async Task CreateProject_MethodA_StartsActiveImmediately_AllowsSpecialistPm_AndGrantsContextualPermissions()
    {
        await using var db = CreateDb();

        var dept = Department.Create("KD", "Phòng Kinh doanh", "Kinh doanh", true).Value!;
        var posHead = Position.Create("MANAGER", "Trưởng phòng", "Quản lý").Value!;
        var posStaff = Position.Create("STAFF", "Chuyên viên", "Nhân sự chính thức").Value!;
        var posIntern = Position.Create("INTERN", "Thực tập sinh", "Thực tập").Value!;
        db.Departments.Add(dept);
        db.Positions.AddRange(posHead, posStaff, posIntern);

        var headUser = CreateActiveUser("head_kd", "head_kd@company.vn", "Minh", "Truong Phong");
        var specialistUser = CreateActiveUser("spec_kd", "spec_kd@company.vn", "Lan", "Chuyen Vien");
        var internUser = CreateActiveUser("intern_kd", "intern_kd@company.vn", "Nam", "Thuc Tap");
        db.Users.AddRange(headUser, specialistUser, internUser);

        dept.SetManager(headUser.Id);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(dept.Id, headUser.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(dept.Id, specialistUser.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(dept.Id, internUser.Id, DepartmentMemberRole.Member).Value!);

        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(headUser.Id, "NV001", "Trưởng phòng Minh", "head_kd@company.vn", dept.Id, posHead.Id).Value!,
            EmployeeProfile.Create(specialistUser.Id, "NV002", "Chuyên viên Lan", "spec_kd@company.vn", dept.Id, posStaff.Id).Value!,
            EmployeeProfile.Create(internUser.Id, "NV003", "Thực tập Nam", "intern_kd@company.vn", dept.Id, posIntern.Id).Value!);

        await db.SaveChangesAsync();

        // 1. Trưởng phòng đăng nhập nhận đủ PROJECT.CREATE & PROJECT.RESTORE; nhân viên thường chưa làm PM không có PROJECT.CREATE
        var permChecker = new PermissionChecker(
            new Mock<Application.Repositories.IUserRepository>().Object,
            new MemoryCache(new MemoryCacheOptions()),
            db);

        var headPerms = await permChecker.GetContextualPermissionsAsync(headUser.Id);
        Assert.Contains("PROJECT.CREATE", headPerms);
        Assert.Contains("PROJECT.RESTORE", headPerms);

        var staffPermsBeforePm = await permChecker.GetContextualPermissionsAsync(specialistUser.Id);
        Assert.DoesNotContain("PROJECT.CREATE", staffPermsBeforePm);

        // 2. Nhân viên thường không tự tạo được dự án
        var staffCurrent = CurrentUserOf(specialistUser.Id);
        var staffAccess = new ProjectAccessService(db, staffCurrent);
        var createByStaff = new CreateProjectCommandHandler(
            new ProjectRepository(db, staffAccess, staffCurrent),
            new DepartmentRepository(db),
            new KanbanBoardRepository(db),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(db),
            staffCurrent,
            new Mock<IPublisher>().Object,
            new DepartmentMemberRepository(db),
            new EmployeeProfileRepository(db),
            staffAccess);

        var staffAttempt = await createByStaff.Handle(
            new CreateProjectCommand(
                "KD-STAFF", "Dự án tự tạo", "", dept.Id, specialistUser.Id,
                Array.Empty<Guid>(), DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(15), ProjectPriority.Medium),
            CancellationToken.None);
        Assert.True(staffAttempt.IsFailure);
        Assert.Equal("Project.CreateDepartmentForbidden", staffAttempt.Error.Code);

        // 3. Trưởng phòng tạo dự án và giao Chuyên viên chính thức trong phòng làm PM -> Thành công & Trạng thái là Active ngay lập tức!
        var headCurrent = CurrentUserOf(headUser.Id);
        var headAccess = new ProjectAccessService(db, headCurrent);
        var createByHead = new CreateProjectCommandHandler(
            new ProjectRepository(db, headAccess, headCurrent),
            new DepartmentRepository(db),
            new KanbanBoardRepository(db),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new UnitOfWork(db),
            headCurrent,
            new Mock<IPublisher>().Object,
            new DepartmentMemberRepository(db),
            new EmployeeProfileRepository(db),
            headAccess);

        var internPmAttempt = await createByHead.Handle(
            new CreateProjectCommand(
                "KD-INTERN", "Dự án giao thực tập", "", dept.Id, internUser.Id,
                Array.Empty<Guid>(), DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(15), ProjectPriority.Medium),
            CancellationToken.None);
        Assert.True(internPmAttempt.IsFailure);
        Assert.Equal("Project.InvalidManager", internPmAttempt.Error.Code);

        var createdRes = await createByHead.Handle(
            new CreateProjectCommand(
                "KD-2612-01", "Chiến dịch Quý 4", "Triển khai ngay", dept.Id, specialistUser.Id,
                Array.Empty<Guid>(), DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(30), ProjectPriority.High),
            CancellationToken.None);

        Assert.True(createdRes.IsSuccess);
        var savedProj = await db.Projects.FirstAsync(p => p.Code == "KD-2612-01");
        Assert.Equal(ProjectStatus.Active, savedProj.Status);
        Assert.True(await headAccess.IsProjectManagerAsync(savedProj.Id, specialistUser.Id));
        Assert.True(await headAccess.IsProjectManagerAsync(savedProj.Id, headUser.Id));
    }

    [Fact]
    public async Task RecycleBin_RestoreTask_And_RestoreActiveDeletedProject_PassThroughProjectAccessBehavior()
    {
        await using var db = CreateDb();

        var dept = Department.Create("IT", "Phòng Kỹ thuật", "IT", true).Value!;
        var posHead = Position.Create("MANAGER", "Trưởng phòng", "Quản lý").Value!;
        db.Departments.Add(dept);
        db.Positions.Add(posHead);

        var headUser = CreateActiveUser("head_it", "head_it@company.vn", "Hiep", "Minh");
        db.Users.Add(headUser);
        dept.SetManager(headUser.Id);
        db.DepartmentMembers.Add(DepartmentMember.Create(dept.Id, headUser.Id, DepartmentMemberRole.Head).Value!);
        db.EmployeeProfiles.Add(EmployeeProfile.Create(headUser.Id, "IT001", "Minh Hiệp", "head_it@company.vn", dept.Id, posHead.Id).Value!);
        await db.SaveChangesAsync();

        var currentUser = CurrentUserOf(headUser.Id);
        var access = new ProjectAccessService(db, currentUser);
        var projectRepo = new ProjectRepository(db, access, currentUser);
        var uow = new UnitOfWork(db);

        var createHandler = new CreateProjectCommandHandler(
            projectRepo,
            new DepartmentRepository(db),
            new KanbanBoardRepository(db),
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            uow,
            currentUser,
            new Mock<IPublisher>().Object,
            new DepartmentMemberRepository(db),
            new EmployeeProfileRepository(db),
            access);

        var created = await createHandler.Handle(
            new CreateProjectCommand(
                "IT-RB-01", "Dự án kiểm thử Thùng rác", "", dept.Id, headUser.Id,
                Array.Empty<Guid>(), DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddDays(20), ProjectPriority.Medium),
            CancellationToken.None);
        Assert.True(created.IsSuccess);

        var project = await db.Projects.FirstAsync(p => p.Code == "IT-RB-01");
        var board = await db.KanbanBoards.Include(b => b.Columns).FirstAsync(b => b.ProjectId == project.Id);
        var todoCol = board.Columns.OrderBy(c => c.OrderIndex).First();

        var task = TaskItem.Create(
            project.Id, board.Id, todoCol.Id,
            "Công việc xóa mềm", "Mô tả", TaskType.Task, TaskPriority.Medium,
            headUser.Id, null, null).Value!;
        task.SoftDelete(headUser.Id);
        db.TaskItems.Add(task);
        await db.SaveChangesAsync();

        // 1. Khôi phục Task đi qua nguyên vẹn ProjectAccessBehavior (không còn bị chặn 403 bởi HasQueryFilter)
        var recycleRepo = new RecycleBinRepository(db);
        var restoreTaskCmd = new RestoreTaskCommand(task.Id);
        var restoreTaskHandler = new RestoreTaskCommandHandler(
            recycleRepo, currentUser, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, uow);
        var taskBehavior = new ProjectAccessBehavior<RestoreTaskCommand, Result>(
            access, currentUser, new Mock<IAuditTrail>().Object);

        var restoreTaskRes = await taskBehavior.Handle(
            restoreTaskCmd,
            ct => restoreTaskHandler.Handle(restoreTaskCmd, ct),
            CancellationToken.None);

        Assert.True(restoreTaskRes.IsSuccess);
        Assert.False((await db.TaskItems.FirstAsync(t => t.Id == task.Id)).IsDeleted);

        // 2. Xóa mềm dự án đang Active vào Thùng rác -> Khôi phục dự án qua ProjectAccessBehavior thành công
        var deleteProjHandler = new DeleteProjectCommandHandler(
            projectRepo, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, uow, currentUser, access);
        var delRes = await deleteProjHandler.Handle(new DeleteProjectCommand(project.Id), CancellationToken.None);
        Assert.True(delRes.IsSuccess);
        Assert.Null(await db.Projects.FirstOrDefaultAsync(p => p.Id == project.Id)); // ẩn khỏi truy vấn thường

        var restoreProjCmd = new RestoreProjectCommand(project.Id);
        var restoreProjHandler = new RestoreProjectCommandHandler(
            recycleRepo, currentUser, new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, uow);
        var projBehavior = new ProjectAccessBehavior<RestoreProjectCommand, Result>(
            access, currentUser, new Mock<IAuditTrail>().Object);

        var restoreProjRes = await projBehavior.Handle(
            restoreProjCmd,
            ct => restoreProjHandler.Handle(restoreProjCmd, ct),
            CancellationToken.None);

        Assert.True(restoreProjRes.IsSuccess);
        var restoredProject = await db.Projects.FirstOrDefaultAsync(p => p.Id == project.Id);
        Assert.NotNull(restoredProject);
        Assert.False(restoredProject!.IsDeleted);
        Assert.Equal(ProjectStatus.Active, restoredProject.Status);
    }
}
