using System.Text.Json;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Email;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Handle.Department.command.UpdateMemberPosition;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetDepartmentMembers;
using EnterpriseTaskManagement.Application.HandlerEvents.Notifications;
using EnterpriseTaskManagement.Application.IntergrationEvent.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Notification;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class DepartmentMembersAndEmailNotificationTests
{
    private static ApplicationDbContext CreateDb(ICurrentUser? currentUser = null)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"dept-email-tests-{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            NullLogger<ApplicationDbContext>.Instance,
            currentUser ?? new Mock<ICurrentUser>().Object);
    }

    private static User CreateActiveUser(string username, string email)
    {
        var u = User.Register(
            Username.Create(username).Value!,
            Email.Create(email).Value!,
            PasswordCredential.Create("hash-123456", "PBKDF2"),
            "Nguyen",
            username,
            Gender.Male).Value!;
        u.ActivateAsAdminCreatedAccount();
        return u;
    }

    [Fact]
    public async Task GetDepartmentMembers_ExcludesStaleCrossDepartmentProfiles_AndPreservesEmployeeJoinedDate()
    {
        await using var db = CreateDb();

        var engDept = Department.Create("ENG", "Phòng Kỹ Thuật", "Engineering", true).Value!;
        var execDept = Department.Create("EXEC", "Ban Điều Hành", "Executive", true).Value!;
        var devPos = Position.Create("DEV", "Lập trình viên", "Dev", engDept.Id).Value!;
        var ceoPos = Position.Create("CEO", "Giám đốc", "CEO", execDept.Id).Value!;

        var engUser = CreateActiveUser("engmember", "eng.member@gmail.com");
        var crossExecUser = CreateActiveUser("execuser", "exec.user@gmail.com");

        var officialJoinedDate = new DateTime(2024, 5, 10, 0, 0, 0, DateTimeKind.Utc);
        var engProfile = EmployeeProfile.Create(
            engUser.Id, "EMP501", "Kỹ Sư A", "eng.member@gmail.com", engDept.Id, devPos.Id).Value!;
        engProfile.SetJoinedDate(officialJoinedDate);
        var execProfile = EmployeeProfile.Create(
            crossExecUser.Id, "EMP502", "Giám Đốc B", "exec.user@gmail.com", execDept.Id, ceoPos.Id).Value!;
        execProfile.SetJoinedDate(officialJoinedDate);

        db.Departments.AddRange(engDept, execDept);
        db.Positions.AddRange(devPos, ceoPos);
        db.Users.AddRange(engUser, crossExecUser);
        db.EmployeeProfiles.AddRange(engProfile, execProfile);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(engDept.Id, engUser.Id, DepartmentMemberRole.Member).Value!,
            // Bản ghi cũ bị sót của execUser trong phòng ENG
            DepartmentMember.Create(engDept.Id, crossExecUser.Id, DepartmentMemberRole.Member).Value!,
            DepartmentMember.Create(execDept.Id, crossExecUser.Id, DepartmentMemberRole.Head).Value!);
        await db.SaveChangesAsync();

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(x => x.GetByIdAsync(engDept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(engDept);

        var access = new Mock<IDepartmentAccessService>();
        access.Setup(x => x.CanViewDepartmentAsync(engDept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var memberRepo = new DepartmentMemberRepository(db);
        var handler = new GetDepartmentMembersQueryHandler(deptRepo.Object, memberRepo, access.Object);

        var result = await handler.Handle(new GetDepartmentMembersQuery(engDept.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var single = Assert.Single(result.Value!);
        Assert.Equal(engUser.Id, single.UserId);
        Assert.Equal("DEV", single.PositionCode);
        Assert.Equal("Active", single.UserStatus);
        Assert.Equal(officialJoinedDate, single.JoinedDate);
    }

    [Fact]
    public async Task UpdateDepartmentMemberPosition_ValidatesScopeAndDepartmentPosition_WithoutAlteringJoinedDate()
    {
        var headUser = CreateActiveUser("head_eng", "head.eng@gmail.com");
        var deputyUser = CreateActiveUser("deputy_eng", "deputy.eng@gmail.com");
        var memberUser = CreateActiveUser("member_eng", "member.eng@gmail.com");

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(deputyUser.Id);
        currentUser.SetupGet(x => x.IsAdmin).Returns(false);

        await using var db = CreateDb(currentUser.Object);

        var engDept = Department.Create("ENG", "Phòng Kỹ Thuật", "Engineering", true).Value!;
        var hrDept = Department.Create("HR_OTHER", "Phòng Nhân Sự", "HR", true).Value!;
        engDept.SetManager(headUser.Id);

        var sharedPos = Position.Create("STAFF", "Nhân viên", "Dùng chung", departmentId: null).Value!;
        var engSeniorPos = Position.Create("SENIOR_DEV", "Lập trình viên cao cấp", "Riêng ENG", departmentId: engDept.Id).Value!;
        var hrOnlyPos = Position.Create("HR_SPEC", "Chuyên viên nhân sự", "Riêng HR", departmentId: hrDept.Id).Value!;

        var companyJoinDate = new DateTime(2023, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        var headProfile = EmployeeProfile.Create(headUser.Id, "EMP601", "Trưởng Phòng", "head.eng@gmail.com", engDept.Id, sharedPos.Id).Value!;
        headProfile.SetJoinedDate(companyJoinDate);
        var deputyProfile = EmployeeProfile.Create(deputyUser.Id, "EMP602", "Phó Phòng", "deputy.eng@gmail.com", engDept.Id, sharedPos.Id).Value!;
        deputyProfile.SetJoinedDate(companyJoinDate);
        var memberProfile = EmployeeProfile.Create(memberUser.Id, "EMP603", "Thành Viên", "member.eng@gmail.com", engDept.Id, sharedPos.Id).Value!;
        memberProfile.SetJoinedDate(companyJoinDate);

        db.Departments.AddRange(engDept, hrDept);
        db.Positions.AddRange(sharedPos, engSeniorPos, hrOnlyPos);
        db.Users.AddRange(headUser, deputyUser, memberUser);
        db.EmployeeProfiles.AddRange(headProfile, deputyProfile, memberProfile);
        db.DepartmentMembers.AddRange(
            DepartmentMember.Create(engDept.Id, headUser.Id, DepartmentMemberRole.Head).Value!,
            DepartmentMember.Create(engDept.Id, deputyUser.Id, DepartmentMemberRole.DeputyHead).Value!,
            DepartmentMember.Create(engDept.Id, memberUser.Id, DepartmentMemberRole.Member).Value!);
        await db.SaveChangesAsync();

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(x => x.GetByIdAsync(engDept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(engDept);
        deptRepo.Setup(x => x.GetByIdAsync(hrDept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(hrDept);
        deptRepo.Setup(x => x.GetPagedAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, object>>?>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Department> { engDept, hrDept });

        var handler = new UpdateDepartmentMemberPositionCommandHandler(
            deptRepo.Object,
            new DepartmentMemberRepository(db),
            new EmployeeProfileRepository(db),
            new PositionRepository(db),
            new UserRepository(db, NullLogger<UserRepository>.Instance),
            currentUser.Object,
            new Mock<IAuditTrail>().Object,
            new UnitOfWork(db));

        // 1. Phó phòng gán chức vụ thuộc đúng phòng ENG cho Thành viên -> Thành công & giữ nguyên JoinedDate
        var okRes = await handler.Handle(
            new UpdateDepartmentMemberPositionCommand(engDept.Id, memberUser.Id, engSeniorPos.Id),
            CancellationToken.None);
        Assert.True(okRes.IsSuccess);
        Assert.Equal(engSeniorPos.Id, memberProfile.PositionId);
        Assert.Equal(companyJoinDate, memberProfile.JoinedDate);

        // 2. Gán chức vụ của phòng HR cho thành viên phòng ENG -> Bị chặn Position.DepartmentMismatch
        var crossPosRes = await handler.Handle(
            new UpdateDepartmentMemberPositionCommand(engDept.Id, memberUser.Id, hrOnlyPos.Id),
            CancellationToken.None);
        Assert.True(crossPosRes.IsFailure);
        Assert.Equal("Position.DepartmentMismatch", crossPosRes.Error.Code);

        // 3. Phó phòng cố đổi chức vụ của Trưởng phòng -> Bị chặn Employee.CannotModifyDepartmentHead
        var headModifyRes = await handler.Handle(
            new UpdateDepartmentMemberPositionCommand(engDept.Id, headUser.Id, engSeniorPos.Id),
            CancellationToken.None);
        Assert.True(headModifyRes.IsFailure);
        Assert.Equal("Employee.CannotModifyDepartmentHead", headModifyRes.Error.Code);
    }

    [Fact]
    public async Task NotificationService_QueuesOutboxEmailOnlyForOfflineDeliverableUsers_AndHandlerSendsEmailWhenUnread()
    {
        await using var db = CreateDb();

        var sender = CreateActiveUser("pm_sender", "pm.sender@gmail.com");
        var offlineRealUser = CreateActiveUser("offline_dev", "offline.dev@gmail.com");
        var onlineRealUser = CreateActiveUser("online_dev", "online.dev@gmail.com");
        var offlineDemoInvalidUser = CreateActiveUser("demo_invalid", "demo.user@example.invalid");
        var offlineEmailMutedUser = CreateActiveUser("muted_dev", "muted.dev@gmail.com");

        var mutedSetting = NotificationSetting.Create(offlineEmailMutedUser.Id);
        mutedSetting.Update(email: false, push: false, sms: false, reminder: true, project: true, mention: true);

        db.Users.AddRange(sender, offlineRealUser, onlineRealUser, offlineDemoInvalidUser, offlineEmailMutedUser);
        db.NotificationSettings.Add(mutedSetting);
        await db.SaveChangesAsync();

        var presence = new Mock<IUserPresenceTracker>();
        presence.Setup(x => x.IsUserOnline(onlineRealUser.Id)).Returns(true);
        presence.Setup(x => x.IsUserOnline(It.Is<Guid>(id => id != onlineRealUser.Id))).Returns(false);

        var notifRepo = new NotificationRepository(db);
        var service = new NotificationService(
            db,
            notifRepo,
            new Mock<INotificationNotifier>().Object,
            new Mock<IWebPushService>().Object,
            new UnitOfWork(db),
            NullLogger<NotificationService>.Instance,
            Options.Create(new WebPushOptions { Enabled = false }),
            presence.Object,
            Options.Create(new NotificationOptions { EmailEnabled = true }));

        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        await service.SendToUsersAsync(
            title: "Bạn được giao công việc mới",
            content: "Công việc 'Tối ưu API' vừa được giao cho bạn.",
            type: NotificationType.Assignment,
            priority: NotificationPriority.High,
            senderUserId: sender.Id,
            recipientUserIds: new[]
            {
                offlineRealUser.Id,
                onlineRealUser.Id,
                offlineDemoInvalidUser.Id,
                offlineEmailMutedUser.Id
            },
            taskId: taskId,
            projectId: projectId,
            boardId: boardId,
            notificationCode: "TASK_ASSIGNED");

        // Chỉ duy nhất offlineRealUser được đưa vào OutboxMessages
        var outboxMsg = Assert.Single(await db.OutboxMessages.ToListAsync());
        var payload = JsonSerializer.Deserialize<NotificationEmailQueuedIntegrationEvent>(outboxMsg.EventData);
        Assert.NotNull(payload);
        Assert.Equal(offlineRealUser.Id, payload!.RecipientUserId);
        Assert.Equal("offline.dev@gmail.com", payload.RecipientEmail);
        Assert.Contains($"taskId={taskId}", payload.DeepLinkPath);

        // Kiểm tra Handler gửi HTML Email khi thông báo chưa đọc
        var emailMock = new Mock<IEmailService>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppUrls:FrontendBaseUrl"] = "https://mhwork.vn"
            })
            .Build();

        var emailHandler = new NotificationEmailQueuedIntegrationEventHandler(
            emailMock.Object,
            config,
            NullLogger<NotificationEmailQueuedIntegrationEventHandler>.Instance,
            notifRepo,
            Options.Create(new EmailSettings
            {
                Host = "smtp.gmail.com",
                Port = 587,
                Username = "noreply@mhwork.vn",
                Password = "app-password",
                FromEmail = "noreply@mhwork.vn"
            }),
            Options.Create(new NotificationOptions { EmailEnabled = true }));

        await emailHandler.Handle(payload, CancellationToken.None);

        emailMock.Verify(
            x => x.SendEmailAsync(
                "offline.dev@gmail.com",
                "[MH Work] Bạn được giao công việc mới",
                It.Is<string>(html => html.Contains($"https://mhwork.vn/projects/{projectId}/kanban?boardId={boardId}&amp;taskId={taskId}")),
                It.IsAny<CancellationToken>()),
            Times.Once);

        // Nếu người nhận đã đọc thông báo trên web trước khi Outbox xử lý -> bỏ qua, không gửi mail lần nữa
        var unreadList = await notifRepo.GetUnreadRecipientsForUpdateAsync(
            offlineRealUser.Id,
            payload.NotificationId,
            kind: null,
            CancellationToken.None);
        Assert.Single(unreadList).MarkAsRead();
        await db.SaveChangesAsync();

        await emailHandler.Handle(payload, CancellationToken.None);
        emailMock.VerifyNoOtherCalls();
    }
}
