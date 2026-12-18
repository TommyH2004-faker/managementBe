using EnterpriseTaskManagement.API.Common.Authorization;
using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Features.Auth.CheckAvailability;
using EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.BulkImportEmployees;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPendingAccounts;
using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Domain.Events.User;
using EnterpriseTaskManagement.Domain.Events.User.Active;
using EnterpriseTaskManagement.Application.HandlerEvents.Employee;
using EnterpriseTaskManagement.Application.IntergrationEvent.Employee;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Text;

namespace EnterpriseTaskManagement.Tests;

public sealed class AuthSelfRegistrationTests
{
    [Fact]
    public void CreateUserCommand_MustNotRequirePermissionAttribute_SoAnonymousSelfRegistrationWorks()
    {
        var attrs = Attribute.GetCustomAttributes(
            typeof(CreateUserCommand),
            typeof(AuthorizePermissionAttribute));

        Assert.Empty(attrs);
    }

    [Fact]
    public async Task Register_WhenSelfRegistrationIsDisabled_ReturnsForbiddenWithoutCreatingUser()
    {
        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        var controller = CreateController(mediator.Object, allowSelfRegistration: false);

        var result = await controller.Register(
            new CreateUserCommand(
                "new.user",
                "new.user@example.com",
                "Password@123",
                "New",
                "User",
                Gender.Other),
            CancellationToken.None);

        var response = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, response.StatusCode);
        Assert.Equal(
            "Auth.SelfRegistrationDisabled",
            response.Value?.GetType().GetProperty("code")?.GetValue(response.Value));
        mediator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void PublicConfig_ReportsConfiguredRegistrationState(
        bool? configuredValue,
        bool expectedValue)
    {
        var controller = CreateController(
            new Mock<IMediator>().Object,
            configuredValue);

        var response = Assert.IsType<OkObjectResult>(controller.GetPublicConfig());
        var actualValue = response.Value?.GetType()
            .GetProperty("allowSelfRegistration")
            ?.GetValue(response.Value);

        Assert.Equal(expectedValue, actualValue);
    }

    [Fact]
    public async Task CheckAvailability_And_CreateUser_DetectDuplicatesWith409Conflict_AndStageRegistrationEmailOutbox()
    {
        var mediatorMock = new Mock<IMediator>();
        var currentUserMock = new Mock<ICurrentUser>();
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(true);
        currentUserMock.SetupGet(u => u.UserId).Returns(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"reg-email-outbox-{Guid.NewGuid()}")
            .Options;

        await using var db = new ApplicationDbContext(
            options,
            mediatorMock.Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUserMock.Object);

        var outboxRepo = new OutboxRepository(db);
        var emailDomainHandler = new EmailRegistedDomainEventHandle(outboxRepo);

        mediatorMock
            .Setup(m => m.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()))
            .Returns<INotification, CancellationToken>(async (evt, ct) =>
            {
                if (evt is EmailVertificationCreateDomainEvent verifyEvt)
                {
                    await emailDomainHandler.Handle(verifyEvt, ct);
                }
            });

        var userRepo = new UserRepository(db, NullLogger<UserRepository>.Instance);
        var verifyRepo = new EmailVerificationRepository(db);
        var roleRepo = new RoleRepository(db);
        var hasherMock = new Mock<IPasswordHasher>();
        hasherMock.Setup(h => h.Hash(It.IsAny<string>())).Returns("HASHED_PW");
        var auditMock = new Mock<IAuditTrail>();
        var uow = new UnitOfWork(db);

        var createHandler = new CreateUserCommandHandler(
            userRepo,
            hasherMock.Object,
            verifyRepo,
            roleRepo,
            auditMock.Object,
            uow);

        // 1. Đăng ký tài khoản hợp lệ -> Thành công + tạo EmailVerification + đẩy OutboxMessage gửi Gmail
        var firstReg = await createHandler.Handle(
            new CreateUserCommand(
                "minh.hiep",
                "MinhHiep@gmail.com",
                "Password@123",
                "Hiệp",
                "Minh",
                Gender.Male),
            CancellationToken.None);

        Assert.True(firstReg.IsSuccess);
        var outboxMessages = await db.OutboxMessages.ToListAsync();
        Assert.Single(outboxMessages);
        Assert.Contains(nameof(EmailRegistedIntergrationEvent), outboxMessages[0].EventType);

        // 2. CheckAvailability ở Bước 1 báo trùng Email (không phân biệt hoa/thường) và báo lỗi typo @gmai.com
        var availabilityHandler = new CheckRegistrationAvailabilityQueryHandler(userRepo);
        var dupCheck = await availabilityHandler.Handle(
            new CheckRegistrationAvailabilityQuery("MINH.HIEP", "minhhiep@GMAIL.com"),
            CancellationToken.None);

        Assert.True(dupCheck.IsSuccess);
        Assert.False(dupCheck.Value!.UsernameAvailable);
        Assert.False(dupCheck.Value!.EmailAvailable);

        var typoCheck = await availabilityHandler.Handle(
            new CheckRegistrationAvailabilityQuery("valid.user", "test@gmai.com"),
            CancellationToken.None);
        Assert.False(typoCheck.Value!.EmailAvailable);

        // 3. Nếu gọi thẳng CreateUserCommand với Email hoặc Username đã tồn tại -> Trả ErrorType.Conflict (409), KHÔNG trả 500
        var dupEmailReg = await createHandler.Handle(
            new CreateUserCommand(
                "other.user",
                "minhhiep@gmail.com",
                "Password@123",
                "Hiệp",
                "Minh",
                Gender.Male),
            CancellationToken.None);

        Assert.True(dupEmailReg.IsFailure);
        Assert.Equal("User.EmailExists", dupEmailReg.Error.Code);
        Assert.Equal(ErrorType.Conflict, dupEmailReg.Error.Type);

        var dupUsernameReg = await createHandler.Handle(
            new CreateUserCommand(
                "MINH.HIEP",
                "another@gmail.com",
                "Password@123",
                "Hiệp",
                "Minh",
                Gender.Male),
            CancellationToken.None);

        Assert.True(dupUsernameReg.IsFailure);
        Assert.Equal("User.UsernameExists", dupUsernameReg.Error.Code);
        Assert.Equal(ErrorType.Conflict, dupUsernameReg.Error.Type);
    }

    [Fact]
    public async Task BulkImportEmployees_StagesWelcomeEmailInOutbox_AndLinksDepartmentMemberToUserId()
    {
        var mediatorMock = new Mock<IMediator>();
        var currentUserMock = new Mock<ICurrentUser>();
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(true);
        currentUserMock.SetupGet(u => u.UserId).Returns(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"bulk-import-email-{Guid.NewGuid()}")
            .Options;

        await using var db = new ApplicationDbContext(
            options,
            mediatorMock.Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUserMock.Object);

        var outboxRepo = new OutboxRepository(db);
        var empDomainHandler = new EmployeeCreatedDomainEventHandler(outboxRepo);

        mediatorMock
            .Setup(m => m.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()))
            .Returns<INotification, CancellationToken>(async (evt, ct) =>
            {
                if (evt is EnterpriseTaskManagement.Domain.Events.Employee.EmployeeCreatedDomainEvent empEvt)
                {
                    await empDomainHandler.Handle(empEvt, ct);
                }
            });

        var role = Role.Create(RoleCode.Create("EMPLOYEE").Value!, "EMPLOYEE", "Employee").Value!;
        var dept = Department.Create("IT", "Phòng Công nghệ", null, true).Value!;
        var pos = Position.Create("DEV", "Lập trình viên", string.Empty).Value!;
        db.Roles.Add(role);
        db.Departments.Add(dept);
        db.Positions.Add(pos);
        await db.SaveChangesAsync();

        var csv = "EmployeeCode,FullName,Email,Phone,DepartmentCode,PositionCode\n" +
                  "NV101,Nguyễn Văn An,an@gmail.com,0901234567,IT,DEV\n";
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        var hasherMock = new Mock<IPasswordHasher>();
        hasherMock.Setup(h => h.Hash(It.IsAny<string>())).Returns("HASHED_TEMP");
        var tempPwMock = new Mock<ITemporaryPasswordGenerator>();
        tempPwMock.Setup(g => g.Generate()).Returns("Temp@12345");

        var bulkHandler = new BulkImportEmployeesCommandHandler(
            new UserRepository(db, NullLogger<UserRepository>.Instance),
            new EmployeeProfileRepository(db),
            new DepartmentRepository(db),
            new DepartmentMemberRepository(db),
            new PositionRepository(db),
            hasherMock.Object,
            tempPwMock.Object,
            new RoleRepository(db),
            new UnitOfWork(db),
            new Mock<IAuditTrail>().Object,
            currentUserMock.Object);

        var importRes = await bulkHandler.Handle(
            new BulkImportEmployeesCommand(stream, "employees.csv"),
            CancellationToken.None);

        Assert.True(importRes.IsSuccess);
        Assert.Equal(1, importRes.Value!.SuccessCount);

        var createdUser = await db.Users.SingleAsync();
        var deptMember = await db.DepartmentMembers.SingleAsync();
        Assert.Equal(createdUser.Id, deptMember.UserId);

        var outboxMessages = await db.OutboxMessages.ToListAsync();
        Assert.Single(outboxMessages);
        Assert.Contains(nameof(EmployeeCreatedIntegrationEvent), outboxMessages[0].EventType);
    }

    [Fact]
    public async Task DepartmentHead_CanOnboardPendingAccountIntoOwnDepartment_AndDuplicateSubmitReturnsConflict()
    {
        var mediatorMock = new Mock<IMediator>();
        var currentUserMock = new Mock<ICurrentUser>();
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(true);
        currentUserMock.SetupGet(u => u.UserId).Returns(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"dept-head-onboard-{Guid.NewGuid()}")
            .Options;

        await using var db = new ApplicationDbContext(
            options,
            mediatorMock.Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUserMock.Object);

        var empRole = Role.Create(RoleCode.Create("EMPLOYEE").Value!, "EMPLOYEE", "Employee").Value!;
        var deptA = Department.Create("IT1", "Phòng Kỹ thuật", null, true).Value!;
        var deptB = Department.Create("SALE", "Phòng Kinh doanh", null, true).Value!;
        var staffPos = Position.Create("DEV", "Lập trình viên", string.Empty).Value!;
        var managerPos = Position.Create("MANAGER", "Trưởng phòng", string.Empty).Value!;

        var cred = PasswordCredential.Create("HASH", "PBKDF2-SHA256");
        var headUser = User.Register(
            Username.Create("truongphong.it").Value!,
            Email.Create("tp.it@gmail.com").Value!,
            cred,
            "Trưởng",
            "Phòng",
            Gender.Male).Value!;
        headUser.ActivateAsAdminCreatedAccount();
        headUser.AssignRole(empRole.Id);

        var pendingUser = User.Register(
            Username.Create("minhchien").Value!,
            Email.Create("hiept81331@gmail.com").Value!,
            cred,
            "Minh",
            "Chiến",
            Gender.Male).Value!;
        pendingUser.ActivateAsAdminCreatedAccount();
        pendingUser.AssignRole(empRole.Id);

        deptA.SetManager(headUser.Id);

        db.Roles.Add(empRole);
        db.Departments.AddRange(deptA, deptB);
        db.Positions.AddRange(staffPos, managerPos);
        db.Users.AddRange(headUser, pendingUser);
        db.DepartmentMembers.Add(DepartmentMember.Create(deptA.Id, headUser.Id, DepartmentMemberRole.Head).Value!);
        await db.SaveChangesAsync();

        currentUserMock.SetupGet(u => u.UserId).Returns(headUser.Id);
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(false);

        var hasherMock = new Mock<IPasswordHasher>();
        hasherMock.Setup(h => h.Hash(It.IsAny<string>())).Returns("HASHED_TEMP");
        var tempPwMock = new Mock<ITemporaryPasswordGenerator>();
        tempPwMock.Setup(g => g.Generate()).Returns("Temp@12345");

        var handler = new CreateEmployeeCommandHandler(
            new UserRepository(db, NullLogger<UserRepository>.Instance),
            new EmployeeProfileRepository(db),
            new Mock<IAuditTrail>().Object,
            new DepartmentRepository(db),
            new DepartmentMemberRepository(db),
            new PositionRepository(db),
            hasherMock.Object,
            tempPwMock.Object,
            new RoleRepository(db),
            new UnitOfWork(db),
            currentUserMock.Object);

        // 1. Trưởng phòng IT1 không được duyệt vào phòng ban khác (deptB)
        var crossDeptRes = await handler.Handle(
            new CreateEmployeeCommand("EMP901", "Minh Chiến", "hiept81331@gmail.com", deptB.Id, staffPos.Id, null, pendingUser.Id),
            CancellationToken.None);
        Assert.True(crossDeptRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, crossDeptRes.Error.Type);

        // 2. Trưởng phòng IT1 không được tự bổ nhiệm chức danh Trưởng phòng
        var assignMgrRes = await handler.Handle(
            new CreateEmployeeCommand("EMP901", "Minh Chiến", "hiept81331@gmail.com", deptA.Id, managerPos.Id, null, pendingUser.Id),
            CancellationToken.None);
        Assert.True(assignMgrRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, assignMgrRes.Error.Type);

        // 3. Duyệt hợp lệ vào đúng phòng ban IT1 với PendingUserId
        var okRes = await handler.Handle(
            new CreateEmployeeCommand("EMP901", "Minh Chiến", "hiept81331@gmail.com", deptA.Id, staffPos.Id, null, pendingUser.Id),
            CancellationToken.None);
        Assert.True(okRes.IsSuccess);
        Assert.True(okRes.Value!.LinkedExistingAccount);
        Assert.Equal(pendingUser.Id, okRes.Value.UserId);
        Assert.Equal(2, await db.Users.CountAsync());
        Assert.Equal(1, await db.EmployeeProfiles.CountAsync());

        // 4. Bấm duyệt lần 2 liên tiếp cùng PendingUserId -> trả 409 Conflict, không tạo thêm bản ghi trùng
        var secondRes = await handler.Handle(
            new CreateEmployeeCommand("EMP902", "Minh Chiến", "hiept81331@gmail.com", deptA.Id, staffPos.Id, null, pendingUser.Id),
            CancellationToken.None);
        Assert.True(secondRes.IsFailure);
        Assert.Equal(ErrorType.Conflict, secondRes.Error.Type);
        Assert.Equal("Employee.UserAlreadyOnboarded", secondRes.Error.Code);
        Assert.Equal(2, await db.Users.CountAsync());
        Assert.Equal(1, await db.EmployeeProfiles.CountAsync());
    }

    [Fact]
    public async Task UpdateEmployeeAndCheckAvailability_PreventDuplicateEmailsAcrossUsersAndProfiles()
    {
        var mediatorMock = new Mock<IMediator>();
        var currentUserMock = new Mock<ICurrentUser>();
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(true);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"emp-email-sync-{Guid.NewGuid()}")
            .Options;

        await using var db = new ApplicationDbContext(
            options,
            mediatorMock.Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUserMock.Object);

        var dept = Department.Create("IT", "Kỹ thuật", null, true).Value!;
        var pos = Position.Create("DEV", "Lập trình viên", string.Empty).Value!;
        var cred = PasswordCredential.Create("HASH", "PBKDF2-SHA256");

        var user1 = User.Register(Username.Create("userone").Value!, Email.Create("one@gmail.com").Value!, cred, "Mot", "Nguyen", Gender.Male).Value!;
        var user2 = User.Register(Username.Create("usertwo").Value!, Email.Create("two@gmail.com").Value!, cred, "Hai", "Tran", Gender.Female).Value!;
        user1.ActivateAsAdminCreatedAccount();
        user2.ActivateAsAdminCreatedAccount();
        currentUserMock.SetupGet(u => u.UserId).Returns(user1.Id);
        var emp1 = EmployeeProfile.Create(user1.Id, "EMP001", "Nguyen Mot", "one@gmail.com", dept.Id, pos.Id).Value!;
        var emp2 = EmployeeProfile.Create(user2.Id, "EMP002", "Tran Hai", "two@gmail.com", dept.Id, pos.Id).Value!;
        var verifiedNewEmail = EmailVerification.Create(
            user2.Id,
            "two.new@gmail.com",
            "usertwo",
            "test-code",
            DateTime.UtcNow.AddMinutes(5)).Value!;
        verifiedNewEmail.Verify();

        db.Departments.Add(dept);
        db.Positions.Add(pos);
        db.Users.AddRange(user1, user2);
        db.EmployeeProfiles.AddRange(emp1, emp2);
        db.EmailVerifications.Add(verifiedNewEmail);
        await db.SaveChangesAsync();

        var userRepo = new UserRepository(db, NullLogger<UserRepository>.Instance);
        var empRepo = new EmployeeProfileRepository(db);

        // 1. CheckAvailability phát hiện trùng email đang có
        var availHandler = new CheckRegistrationAvailabilityQueryHandler(userRepo, empRepo);
        var availRes = await availHandler.Handle(new CheckRegistrationAvailabilityQuery("newuser", "one@gmail.com"), CancellationToken.None);
        Assert.True(availRes.IsSuccess);
        Assert.False(availRes.Value!.EmailAvailable);

        // 2. Email mới chưa được xác minh không thể thay đổi tài khoản
        var updateHandler = new UpdateEmployeeCommandHandler(
            empRepo,
            userRepo,
            new DepartmentRepository(db),
            new DepartmentMemberRepository(db),
            new PositionRepository(db),
            new Mock<IAuditTrail>().Object,
            new UnitOfWork(db),
            currentUserMock.Object,
            new Mock<IUserSessionRepository>().Object);

        var dupUpdate = await updateHandler.Handle(new UpdateEmployeeCommand
        {
            EmployeeId = emp2.Id,
            EmployeeCode = "EMP002",
            FullName = "Tran Hai",
            Email = "one@gmail.com",
            DepartmentId = dept.Id,
            PositionId = pos.Id,
            IsActive = true
        }, CancellationToken.None);

        Assert.True(dupUpdate.IsFailure);
        Assert.Equal("User.EmailNotVerified", dupUpdate.Error.Code);
        Assert.Equal(ErrorType.Forbidden, dupUpdate.Error.Type);

        // 3. Email đã xác minh được đồng bộ cả EmployeeProfiles lẫn Users
        var okUpdate = await updateHandler.Handle(new UpdateEmployeeCommand
        {
            EmployeeId = emp2.Id,
            EmployeeCode = "EMP002",
            FullName = "Tran Hai",
            Email = "two.new@gmail.com",
            DepartmentId = dept.Id,
            PositionId = pos.Id,
            IsActive = true
        }, CancellationToken.None);

        Assert.True(okUpdate.IsSuccess);
        var reloadedEmp2 = await db.EmployeeProfiles.AsNoTracking().SingleAsync(e => e.Id == emp2.Id);
        var reloadedUser2 = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user2.Id);
        Assert.Equal("two.new@gmail.com", reloadedEmp2.Email);
        Assert.Equal("two.new@gmail.com", reloadedUser2.Email.Value);
    }

    [Fact]
    public async Task PendingAccounts_ScopedToRequestedDepartmentHead_AndBlocksOtherDepartmentHead()
    {
        var mediatorMock = new Mock<IMediator>();
        var currentUserMock = new Mock<ICurrentUser>();
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(true);
        currentUserMock.SetupGet(u => u.UserId).Returns(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"pending-dept-scope-{Guid.NewGuid()}")
            .Options;

        await using var db = new ApplicationDbContext(
            options,
            mediatorMock.Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUserMock.Object);

        var empRole = Role.Create(RoleCode.Create("EMPLOYEE").Value!, "EMPLOYEE", "Employee").Value!;
        var deptA = Department.Create("IT1", "Phòng Kỹ thuật", null, true).Value!;
        var deptB = Department.Create("SALE", "Phòng Kinh doanh", null, true).Value!;
        var staffPos = Position.Create("DEV", "Lập trình viên", string.Empty).Value!;
        var cred = PasswordCredential.Create("HASH", "PBKDF2-SHA256");

        var headA = User.Register(Username.Create("head.a").Value!, Email.Create("heada@gmail.com").Value!, cred, "A", "Nguyen", Gender.Male).Value!;
        var headB = User.Register(Username.Create("head.b").Value!, Email.Create("headb@gmail.com").Value!, cred, "B", "Tran", Gender.Male).Value!;
        var applicantA = User.Register(Username.Create("applicant.a").Value!, Email.Create("appa@gmail.com").Value!, cred, "Ung", "Vien", Gender.Female, deptA.Id).Value!;

        headA.AssignRole(empRole.Id);
        headB.AssignRole(empRole.Id);
        applicantA.AssignRole(empRole.Id);
        deptA.SetManager(headA.Id);
        deptB.SetManager(headB.Id);

        db.Roles.Add(empRole);
        db.Departments.AddRange(deptA, deptB);
        db.Positions.Add(staffPos);
        db.Users.AddRange(headA, headB, applicantA);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(deptA.Id, headA.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(deptB.Id, headB.Id, DepartmentMemberRole.Head).Value!);
        await db.SaveChangesAsync();

        var empRepo = new EmployeeProfileRepository(db);
        var userRepo = new UserRepository(db, NullLogger<UserRepository>.Instance);
        var deptRepo = new DepartmentRepository(db);
        var memberRepo = new DepartmentMemberRepository(db);

        // 1. Trưởng phòng A thấy ứng viên xin vào Phòng A
        currentUserMock.SetupGet(u => u.UserId).Returns(headA.Id);
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(false);

        var pendingHandler = new GetPendingAccountsQueryHandler(
            empRepo, currentUserMock.Object, userRepo, deptRepo, memberRepo);
        var resA = await pendingHandler.Handle(new GetPendingAccountsQuery(), CancellationToken.None);
        Assert.True(resA.IsSuccess);
        Assert.Contains(resA.Value!, p => p.UserId == applicantA.Id && p.RequestedDepartmentId == deptA.Id && p.RequestedDepartmentName == "Phòng Kỹ thuật");

        // 2. Trưởng phòng B không thấy ứng viên xin vào Phòng A
        currentUserMock.SetupGet(u => u.UserId).Returns(headB.Id);
        var resB = await pendingHandler.Handle(new GetPendingAccountsQuery(), CancellationToken.None);
        Assert.True(resB.IsSuccess);
        Assert.DoesNotContain(resB.Value!, p => p.UserId == applicantA.Id);

        // 3. Trưởng phòng B cố duyệt ứng viên Phòng A vào Phòng B -> 403 Forbidden
        var hasherMock = new Mock<IPasswordHasher>();
        var tempPwMock = new Mock<ITemporaryPasswordGenerator>();
        var createEmpHandler = new CreateEmployeeCommandHandler(
            userRepo, empRepo, new Mock<IAuditTrail>().Object, deptRepo, memberRepo,
            new PositionRepository(db), hasherMock.Object, tempPwMock.Object, new RoleRepository(db),
            new UnitOfWork(db), currentUserMock.Object);

        var forbiddenRes = await createEmpHandler.Handle(
            new CreateEmployeeCommand("EMP999", "Ung Vien", "appa@gmail.com", deptB.Id, staffPos.Id, null, applicantA.Id),
            CancellationToken.None);
        Assert.True(forbiddenRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, forbiddenRes.Error.Type);
    }

    [Fact]
    public async Task HrDepartmentMember_CanViewAndOnboardPendingAccountsAcrossAllDepartments()
    {
        var mediatorMock = new Mock<IMediator>();
        var currentUserMock = new Mock<ICurrentUser>();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"hr-dept-onboard-{Guid.NewGuid()}")
            .Options;

        await using var db = new ApplicationDbContext(
            options,
            mediatorMock.Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUserMock.Object);

        var empRole = Role.Create(RoleCode.Create("EMPLOYEE").Value!, "EMPLOYEE", "Employee").Value!;
        var hrDept = Department.Create("HR", "Phòng Hành chính - Nhân sự", null, true).Value!;
        var engDept = Department.Create("ENGINEERING", "Phòng Phát triển phần mềm", null, true).Value!;
        var hrPos = Position.Create("HR_SPECIALIST", "Chuyên viên nhân sự", string.Empty).Value!;
        var devPos = Position.Create("DEV", "Lập trình viên", string.Empty).Value!;
        var cred = PasswordCredential.Create("HASH", "PBKDF2-SHA256");

        var hrUser = User.Register(Username.Create("hr.staff").Value!, Email.Create("hrstaff@gmail.com").Value!, cred, "Lan", "Pham", Gender.Female).Value!;
        hrUser.AssignRole(empRole.Id);
        var hrProfile = EmployeeProfile.Create(hrUser.Id, "HR001", "Pham Lan", "hrstaff@gmail.com", hrDept.Id, hrPos.Id).Value!;

        var applicant = User.Register(Username.Create("dev.new").Value!, Email.Create("devnew@gmail.com").Value!, cred, "Nam", "Le", Gender.Male, engDept.Id).Value!;
        applicant.AssignRole(empRole.Id);

        db.Roles.Add(empRole);
        db.Departments.AddRange(hrDept, engDept);
        db.Positions.AddRange(hrPos, devPos);
        db.Users.AddRange(hrUser, applicant);
        db.EmployeeProfiles.Add(hrProfile);
        await db.SaveChangesAsync();

        currentUserMock.SetupGet(u => u.UserId).Returns(hrUser.Id);
        currentUserMock.SetupGet(u => u.IsAdmin).Returns(false);

        var empRepo = new EmployeeProfileRepository(db);
        var userRepo = new UserRepository(db, NullLogger<UserRepository>.Instance);
        var deptRepo = new DepartmentRepository(db);
        var memberRepo = new DepartmentMemberRepository(db);

        // 1. Nhân sự thuộc phòng HR thấy ứng viên xin vào phòng ENGINEERING
        var pendingHandler = new GetPendingAccountsQueryHandler(
            empRepo, currentUserMock.Object, userRepo, deptRepo, memberRepo);
        var pendingRes = await pendingHandler.Handle(new GetPendingAccountsQuery(), CancellationToken.None);
        Assert.True(pendingRes.IsSuccess);
        Assert.Contains(pendingRes.Value!, p => p.UserId == applicant.Id && p.RequestedDepartmentId == engDept.Id);

        // 2. Nhân sự thuộc phòng HR duyệt ứng viên vào phòng ENGINEERING thành công
        var hasherMock = new Mock<IPasswordHasher>();
        var tempPwMock = new Mock<ITemporaryPasswordGenerator>();
        var createEmpHandler = new CreateEmployeeCommandHandler(
            userRepo, empRepo, new Mock<IAuditTrail>().Object, deptRepo, memberRepo,
            new PositionRepository(db), hasherMock.Object, tempPwMock.Object, new RoleRepository(db),
            new UnitOfWork(db), currentUserMock.Object);

        var approveRes = await createEmpHandler.Handle(
            new CreateEmployeeCommand(string.Empty, "Le Nam", "devnew@gmail.com", engDept.Id, devPos.Id, null, applicant.Id),
            CancellationToken.None);
        Assert.True(approveRes.IsSuccess);
        Assert.True(approveRes.Value!.LinkedExistingAccount);

        // 3. Nhân sự thuộc phòng HR gọi GetAllDepartmentQueriesHandler phải nhận đủ mọi phòng ban (HR + ENGINEERING), không bị kẹt ở riêng phòng HR
        var getAllDeptsHandler = new GetAllDepartmentQueriesHandler(
            deptRepo,
            memberRepo,
            empRepo,
            currentUserMock.Object,
            userRepo);

        var deptsRes = await getAllDeptsHandler.Handle(
            new GetAllDepartmentQueries(null, null, null, null, null, null, null, "Name", false, 1, 50),
            CancellationToken.None);

        Assert.True(deptsRes.IsSuccess);
        Assert.Equal(2, deptsRes.Value!.TotalCount);
        Assert.Contains(deptsRes.Value.Items, d => d.Id == hrDept.Id);
        Assert.Contains(deptsRes.Value.Items, d => d.Id == engDept.Id);
    }

    private static AuthController CreateController(
        IMediator mediator,
        bool? allowSelfRegistration)
    {
        var values = new Dictionary<string, string?>();
        if (allowSelfRegistration.HasValue)
        {
            values["Security:AllowSelfRegistration"] = allowSelfRegistration.Value.ToString();
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        return new AuthController(
            mediator,
            configuration,
            new Mock<ICurrentUser>().Object,
            new Mock<IJwtProvider>().Object,
            new Mock<IWebHostEnvironment>().Object);
    }
}
