using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RequestProjectActivation;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class ProjectGovernanceAndPlanningTests
{
    [Theory]
    [InlineData(true)]  // Kể cả Admin cũng bị chặn nếu PM không thỏa IsEligibleProjectManager (R1)
    [InlineData(false)] // Manager cũng bị chặn
    public async Task CreateProject_IneligibleManager_Returns400ProjectInvalidManager(bool isAdmin)
    {
        var dept = Department.Create("IT", "Phòng Công nghệ", "", true).Value!;
        var creatorId = Guid.NewGuid();
        var ineligibleManagerId = Guid.NewGuid();

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.GetByIdAsync(dept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dept);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.IsEligibleProjectManagerAsync(creatorId, dept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        access.Setup(a => a.IsEligibleProjectManagerAsync(ineligibleManagerId, dept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(creatorId);
        currentUser.Setup(u => u.IsAdmin).Returns(isAdmin);

        var handler = new CreateProjectCommandHandler(
            new Mock<IProjectRepository>().Object,
            deptRepo.Object,
            new Mock<IKanbanBoardRepository>().Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            new Mock<IPublisher>().Object,
            projectAccessService: access.Object);

        var res = await handler.Handle(
            new CreateProjectCommand(
                "PJ-BADPM",
                "Dự án thử nghiệm",
                "Mô tả",
                dept.Id,
                ineligibleManagerId,
                Array.Empty<Guid>(),
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(30),
                ProjectPriority.Medium),
            CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Project.InvalidManager", res.Error.Code);
        Assert.Equal(ErrorType.Validation, res.Error.Type);
    }

    [Fact]
    public async Task CreateProject_NonAdminManager_CannotCreateProjectForOtherDepartment()
    {
        var deptB = Department.Create("MKT", "Phòng Marketing", "", true).Value!;
        var managerOfDeptA = Guid.NewGuid();

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.GetByIdAsync(deptB.Id, It.IsAny<CancellationToken>())).ReturnsAsync(deptB);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.IsEligibleProjectManagerAsync(managerOfDeptA, deptB.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerOfDeptA);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var handler = new CreateProjectCommandHandler(
            new Mock<IProjectRepository>().Object,
            deptRepo.Object,
            new Mock<IKanbanBoardRepository>().Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            new Mock<IPublisher>().Object,
            projectAccessService: access.Object);

        var res = await handler.Handle(
            new CreateProjectCommand(
                "PJ-OTHER",
                "Dự án phòng khác",
                "Mô tả",
                deptB.Id,
                managerOfDeptA,
                Array.Empty<Guid>(),
                DateTime.UtcNow,
                DateTime.UtcNow.AddDays(30),
                ProjectPriority.Medium),
            CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Project.CreateDepartmentForbidden", res.Error.Code);
        Assert.Equal(ErrorType.Forbidden, res.Error.Type);
    }

    [Fact]
    public async Task ChangeProjectStatus_TransferredPmLosesPermission403_WhileAdminAndDeptHeadCanStillActivate()
    {
        var transferredPmId = Guid.NewGuid();
        var deptHeadId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var project = Project.Create(
            "PJ-MOVE", "Dự án chuyển PM", "", Guid.NewGuid(), transferredPmId,
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        // PM cũ dù vẫn là project.ManagerId nhưng đã chuyển phòng -> IsProjectManagerAsync trả false (R5)
        access.Setup(a => a.IsProjectManagerAsync(project.Id, transferredPmId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        access.Setup(a => a.IsProjectManagerAsync(project.Id, deptHeadId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // 1. PM cũ kích hoạt -> bị chặn 403
        var pmUser = new Mock<ICurrentUser>();
        pmUser.Setup(u => u.UserId).Returns(transferredPmId);
        pmUser.Setup(u => u.IsAdmin).Returns(false);

        var pmHandler = new ChangeProjectStatusCommandHandler(
            projRepo.Object, new Mock<ITaskItemRepository>().Object, new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object, pmUser.Object,
            new Mock<IPublisher>().Object, access.Object);

        var pmRes = await pmHandler.Handle(new ChangeProjectStatusCommand(project.Id, "start"), CancellationToken.None);
        Assert.True(pmRes.IsFailure);
        Assert.Equal("Project.StatusChangeForbidden", pmRes.Error.Code);
        Assert.Equal(ErrorType.Forbidden, pmRes.Error.Type);

        // 2. Trưởng phòng chủ quản kích hoạt -> thành công
        var headUser = new Mock<ICurrentUser>();
        headUser.Setup(u => u.UserId).Returns(deptHeadId);
        headUser.Setup(u => u.IsAdmin).Returns(false);

        var headHandler = new ChangeProjectStatusCommandHandler(
            projRepo.Object, new Mock<ITaskItemRepository>().Object, new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object, headUser.Object,
            new Mock<IPublisher>().Object, access.Object);

        var headRes = await headHandler.Handle(new ChangeProjectStatusCommand(project.Id, "start"), CancellationToken.None);
        Assert.True(headRes.IsSuccess);
        Assert.Equal(ProjectStatus.Active, project.Status);

        // 3. Admin chuyển Active -> Planning -> thành công
        var adminUser = new Mock<ICurrentUser>();
        adminUser.Setup(u => u.UserId).Returns(adminId);
        adminUser.Setup(u => u.IsAdmin).Returns(true);

        var adminHandler = new ChangeProjectStatusCommandHandler(
            projRepo.Object, new Mock<ITaskItemRepository>().Object, new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object, adminUser.Object,
            new Mock<IPublisher>().Object, access.Object);

        var replanRes = await adminHandler.Handle(new ChangeProjectStatusCommand(project.Id, "planning", "Lập kế hoạch lại"), CancellationToken.None);
        Assert.True(replanRes.IsSuccess);
        Assert.Equal(ProjectStatus.Planning, project.Status);
    }

    [Fact]
    public void ReturnToPlanning_AllowedFromActiveAndOnHold_BlockedFromCancelled()
    {
        var pmId = Guid.NewGuid();
        var project = Project.Create("PJ-RP", "Replan Proj", "", Guid.NewGuid(), pmId, DateTime.UtcNow, DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;

        // Planning -> Active -> Planning (OK)
        Assert.True(project.Start(pmId).IsSuccess);
        Assert.True(project.ReturnToPlanning("Cập nhật kế hoạch", pmId).IsSuccess);
        Assert.Equal(ProjectStatus.Planning, project.Status);

        // Planning -> Active -> OnHold -> Planning (OK)
        Assert.True(project.Start(pmId).IsSuccess);
        Assert.True(project.PutOnHold("Tạm dừng", pmId).IsSuccess);
        Assert.True(project.ReturnToPlanning("Lập kế hoạch lại sau tạm dừng", pmId).IsSuccess);
        Assert.Equal(ProjectStatus.Planning, project.Status);

        // Cancelled -> Planning (BLOCKED trong giai đoạn đầu)
        Assert.True(project.Cancel("Hủy", pmId).IsSuccess);
        var fromCancelled = project.ReturnToPlanning("Thử mở lại Planning", pmId);
        Assert.True(fromCancelled.IsFailure);
    }

    [Fact]
    public async Task RequestProjectActivation_AllowsOneRequestPerPlanningCycle_ResetsAfterReturnToPlanning()
    {
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var project = Project.Create("PJ-CYC", "Cycle Proj", "", Guid.NewGuid(), managerId, DateTime.UtcNow, DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;

        var sentKeys = new HashSet<string>();
        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, employeeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        var notifRepo = new Mock<INotificationRepository>();
        notifRepo.Setup(r => r.ExistsByDeduplicationKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) => sentKeys.Contains(key));

        var notifService = new Mock<INotificationService>();
        notifService.Setup(s => s.SendToEmployeesAsync(
                It.IsAny<string>(), It.IsAny<string>(), NotificationType.Project, NotificationPriority.High,
                employeeId, It.IsAny<IEnumerable<Guid>>(), null, null, null, project.Id, null,
                "PROJECT_ACTIVATION_REQUESTED", It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string _, NotificationType _, NotificationPriority _, Guid _, IEnumerable<Guid> _,
                Guid? _, Guid? _, Guid? _, Guid? _, Guid? _, string? _, string? dedupKey, bool _, CancellationToken _) =>
            {
                if (!string.IsNullOrEmpty(dedupKey)) sentKeys.Add(dedupKey);
            })
            .Returns(Task.CompletedTask);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(employeeId);

        var handler = new RequestProjectActivationCommandHandler(
            projRepo.Object, access.Object, notifRepo.Object, notifService.Object,
            new Mock<IDepartmentRepository>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, currentUser.Object);

        // Đợt Planning 1: gửi lần 1 OK, lần 2 bị chặn 409
        Assert.True((await handler.Handle(new RequestProjectActivationCommand(project.Id), CancellationToken.None)).IsSuccess);
        var dup1 = await handler.Handle(new RequestProjectActivationCommand(project.Id), CancellationToken.None);
        Assert.True(dup1.IsFailure);
        Assert.Equal("Project.ActivationAlreadyRequested", dup1.Error.Code);

        // Kích hoạt rồi chuyển về Planning đợt 2 (mốc thời gian mới)
        Assert.True(project.Start(managerId, DateTime.UtcNow.AddMinutes(1)).IsSuccess);
        Assert.True(project.ReturnToPlanning("Lập kế hoạch đợt 2", managerId, DateTime.UtcNow.AddMinutes(2)).IsSuccess);

        // Đợt Planning 2: gửi lại 1 lần OK, lần 2 tiếp tục bị chặn 409
        Assert.True((await handler.Handle(new RequestProjectActivationCommand(project.Id), CancellationToken.None)).IsSuccess);
        var dup2 = await handler.Handle(new RequestProjectActivationCommand(project.Id), CancellationToken.None);
        Assert.True(dup2.IsFailure);
        Assert.Equal("Project.ActivationAlreadyRequested", dup2.Error.Code);
    }
}
