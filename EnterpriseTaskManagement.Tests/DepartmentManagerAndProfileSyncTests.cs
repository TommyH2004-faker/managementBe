using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Handle.Profile.command.UpdateMyProfile;
using EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class DepartmentManagerAndProfileSyncTests
{
    private static ApplicationDbContext CreateDb(ICurrentUser currentUser)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_deptmgr_profile_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            currentUser);
    }

    [Fact]
    public async Task DepartmentManager_CanCompleteProjectOfOwnDepartment_AndBlockedOnOtherDepartment()
    {
        var deptHeadUserId = Guid.NewGuid();
        var otherDeptHeadUserId = Guid.NewGuid();
        var pmUserId = Guid.NewGuid();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(deptHeadUserId);
        currentUser.SetupGet(x => x.IsAdmin).Returns(false);

        await using var db = CreateDb(currentUser.Object);

        var deptA = Department.Create("IT", "Phòng Công Nghệ", "IT Dept", true).Value!;
        deptA.SetManager(deptHeadUserId);

        var deptB = Department.Create("HR", "Phòng Nhân Sự", "HR Dept", true).Value!;
        deptB.SetManager(otherDeptHeadUserId);

        db.Departments.AddRange(deptA, deptB);
        db.DepartmentMembers.Add(DepartmentMember.Create(deptA.Id, deptHeadUserId, DepartmentMemberRole.Head).Value!);

        var projectA = Project.Create(
            "PRJ-A",
            "Dự án IT",
            "Thuộc phòng IT",
            deptA.Id,
            pmUserId,
            DateTime.UtcNow.AddDays(-5),
            DateTime.UtcNow.AddDays(20),
            ProjectPriority.High).Value!;
        projectA.Start(pmUserId);

        var projectB = Project.Create(
            "PRJ-B",
            "Dự án HR",
            "Thuộc phòng HR",
            deptB.Id,
            otherDeptHeadUserId,
            DateTime.UtcNow.AddDays(-5),
            DateTime.UtcNow.AddDays(20),
            ProjectPriority.Medium).Value!;
        projectB.Start(otherDeptHeadUserId);

        db.Projects.AddRange(projectA, projectB);
        await db.SaveChangesAsync();

        var accessService = new ProjectAccessService(db, currentUser.Object);

        Assert.True(await accessService.IsProjectManagerAsync(projectA.Id, deptHeadUserId));
        Assert.False(await accessService.IsProjectManagerAsync(projectB.Id, deptHeadUserId));

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(projectA.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projectA);
        projectRepo.Setup(r => r.GetByIdAsync(projectB.Id, It.IsAny<CancellationToken>())).ReturnsAsync(projectB);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.CountIncompleteTasksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var uow = new UnitOfWork(db);
        var handler = new ChangeProjectStatusCommandHandler(
            projectRepo.Object,
            taskRepo.Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            uow,
            currentUser.Object,
            new Mock<IPublisher>().Object,
            accessService);

        var completeOwnDeptResult = await handler.Handle(
            new ChangeProjectStatusCommand(projectA.Id, "complete"),
            CancellationToken.None);

        Assert.True(completeOwnDeptResult.IsSuccess);
        Assert.Equal(ProjectStatus.Completed, projectA.Status);

        var completeOtherDeptResult = await handler.Handle(
            new ChangeProjectStatusCommand(projectB.Id, "complete"),
            CancellationToken.None);

        Assert.True(completeOtherDeptResult.IsFailure);
        Assert.Equal("Project.StatusChangeForbidden", completeOtherDeptResult.Error.Code);
    }

    [Fact]
    public async Task UpdateMyProfile_SingleFieldEdit_AndEmailSyncAcrossUserAndEmployeeInOneTransaction()
    {
        var currentUser = new Mock<ICurrentUser>();
        await using var db = CreateDb(currentUser.Object);

        var dept = Department.Create("ENG", "Kỹ Thuật", "", true).Value!;
        var pos = Position.Create("MANAGER", "Quản lý", "").Value!;
        db.Departments.Add(dept);
        db.Positions.Add(pos);

        var user = User.Register(
            Username.Create("manager_it").Value!,
            Email.Create("old.manager@company.vn").Value!,
            PasswordCredential.Create("hashed_pw_123456", "PBKDF2-SHA256"),
            "Nguyễn",
            "An",
            Gender.Male).Value!;
        user.ActivateAsAdminCreatedAccount();
        db.Users.Add(user);

        var emp = EmployeeProfile.Create(
            user.Id,
            "EMP-009",
            "Nguyễn An",
            "old.manager@company.vn",
            dept.Id,
            pos.Id).Value!;
        var verifiedNewEmail = EmailVerification.Create(
            user.Id,
            "new.manager@gmail.com",
            "manager_it",
            "verification-code",
            DateTime.UtcNow.AddMinutes(5)).Value!;
        verifiedNewEmail.Verify();
        db.EmployeeProfiles.Add(emp);
        db.EmailVerifications.Add(verifiedNewEmail);
        await db.SaveChangesAsync();

        currentUser.SetupGet(x => x.UserId).Returns(user.Id);

        var userRepo = new UserRepository(db, new Mock<ILogger<UserRepository>>().Object);
        var empRepo = new EmployeeProfileRepository(db);
        var uow = new UnitOfWork(db);

        var handler = new UpdateMyProfileCommandHandler(
            userRepo,
            empRepo,
            uow,
            currentUser.Object,
            new Mock<IUserSessionRepository>().Object);

        // 1) Chỉ sửa duy nhất 1 trường (Số điện thoại) -> thành công, giữ nguyên tên, email, username, phòng ban, chức vụ
        var phoneOnlyRes = await handler.Handle(
            new UpdateMyProfileCommand(PhoneNumber: "0909123456"),
            CancellationToken.None);

        Assert.True(phoneOnlyRes.IsSuccess);
        Assert.Equal("0909123456", phoneOnlyRes.Value!.User.PhoneNumber);
        Assert.Equal("old.manager@company.vn", phoneOnlyRes.Value.User.Email);
        Assert.Equal("Nguyễn An", phoneOnlyRes.Value.User.FullName);

        // 2) Đổi Họ tên (kể cả tên 1 từ) + Email -> đồng bộ cả User lẫn EmployeeProfile, giữ nguyên Username & Chức vụ phòng ban
        var syncRes = await handler.Handle(
            new UpdateMyProfileCommand(
                Email: "new.manager@gmail.com",
                FullName: "Trưởng Phòng IT"),
            CancellationToken.None);

        Assert.True(syncRes.IsSuccess);
        Assert.Equal("manager_it", syncRes.Value!.User.Username);
        Assert.Equal("new.manager@gmail.com", syncRes.Value.User.Email);
        Assert.Equal("new.manager@gmail.com", syncRes.Value.Employee!.Email);
        Assert.Equal("Trưởng Phòng IT", syncRes.Value.User.FullName);
        Assert.Equal("Trưởng Phòng IT", syncRes.Value.Employee.FullName);
        Assert.Equal(dept.Id, syncRes.Value.Employee.DepartmentId);
        Assert.Equal(pos.Id, syncRes.Value.Employee.PositionId);

        // 3) Kiểm tra từ chối Email / Gmail sai định dạng & Số điện thoại sai định dạng
        var badGmailRes = await handler.Handle(
            new UpdateMyProfileCommand(Email: "sai_dinh_dang@gmai.com"),
            CancellationToken.None);
        Assert.True(badGmailRes.IsFailure);
        Assert.Equal("Email.InvalidGmail", badGmailRes.Error.Code);

        var badEmailNoTldRes = await handler.Handle(
            new UpdateMyProfileCommand(Email: "user@gmail"),
            CancellationToken.None);
        Assert.True(badEmailNoTldRes.IsFailure);

        var badPhoneRes = await handler.Handle(
            new UpdateMyProfileCommand(PhoneNumber: "09123abc"),
            CancellationToken.None);
        Assert.True(badPhoneRes.IsFailure);
        Assert.Equal("Profile.Phone.InvalidFormat", badPhoneRes.Error.Code);
    }

    [Fact]
    public async Task DepartmentContextualPermissions_UseMembershipRoleAndRequireEmployeeProfiles()
    {
        var currentUser = new Mock<ICurrentUser>();
        await using var db = CreateDb(currentUser.Object);

        var department = Department.Create("ENG", "Kỹ thuật", "", true).Value!;
        var managerPosition = Position.Create("DEPARTMENT_MANAGER", "Trưởng phòng", "").Value!;
        var staffPosition = Position.Create("STAFF", "Nhân viên", "").Value!;
        var titleOnlyUser = User.Register(
            Username.Create("title_only_manager").Value!,
            Email.Create("title.only@example.invalid").Value!,
            PasswordCredential.Create("test-hash", "PBKDF2-SHA256"),
            "Title",
            "Only",
            Gender.Other).Value!;
        var deputyUser = User.Register(
            Username.Create("department_deputy").Value!,
            Email.Create("deputy@example.invalid").Value!,
            PasswordCredential.Create("test-hash", "PBKDF2-SHA256"),
            "Department",
            "Deputy",
            Gender.Other).Value!;
        titleOnlyUser.ActivateAsAdminCreatedAccount();
        deputyUser.ActivateAsAdminCreatedAccount();

        db.Departments.Add(department);
        db.Positions.AddRange(managerPosition, staffPosition);
        db.Users.AddRange(titleOnlyUser, deputyUser);
        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(
                titleOnlyUser.Id,
                "EMP-TITLE",
                "Title Only",
                "title.only@example.invalid",
                department.Id,
                managerPosition.Id).Value!,
            EmployeeProfile.Create(
                deputyUser.Id,
                "EMP-DEPUTY",
                "Department Deputy",
                "deputy@example.invalid",
                department.Id,
                staffPosition.Id).Value!);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(
                department.Id,
                titleOnlyUser.Id,
                DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(
                department.Id,
                deputyUser.Id,
                DepartmentMemberRole.DeputyHead).Value!);
        await db.SaveChangesAsync();

        var checker = new PermissionChecker(
            new Mock<IUserRepository>().Object,
            db);

        var titleOnlyPermissions = await checker.GetContextualPermissionsAsync(titleOnlyUser.Id);
        Assert.DoesNotContain("EMPLOYEE.CREATE", titleOnlyPermissions);
        Assert.DoesNotContain("EMPLOYEE.UPDATE", titleOnlyPermissions);
        Assert.DoesNotContain("DEPARTMENT_MEMBER.ADD", titleOnlyPermissions);

        var deputyPermissions = await checker.GetContextualPermissionsAsync(deputyUser.Id);
        Assert.Contains("EMPLOYEE.CREATE", deputyPermissions);
        Assert.Contains("EMPLOYEE.UPDATE", deputyPermissions);
        Assert.Contains("DEPARTMENT_MEMBER.ADD", deputyPermissions);

        Assert.Equal(2, await db.EmployeeProfiles.CountAsync());
        Assert.Equal(1, await db.EmployeeProfiles.CountAsync(profile => profile.UserId == titleOnlyUser.Id));
        Assert.Equal(1, await db.EmployeeProfiles.CountAsync(profile => profile.UserId == deputyUser.Id));
    }
}
