using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Queries.GetSessionManagement;
using EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectManager;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Runtime.CompilerServices;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class FollowUpDecisionsAndReportTests
{
    private static ApplicationDbContext CreateInMemoryDb()
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_followup_{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);
    }

    [Fact]
    public async Task ChangeProjectManager_OnlyAdminAllowed_PromotesNewPm_KeepsOldPmAsMember_AndAudits()
    {
        var adminId = Guid.NewGuid();
        var oldPmId = Guid.NewGuid();
        var newPmUserId = Guid.NewGuid();
        var project = Project.Create("PM1", "Dự án Chuyển PM", "Desc", Guid.NewGuid(), oldPmId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.High).Value!;
        project.Start();

        var oldPmMember = ProjectMember.Create(project.Id, oldPmId, ProjectMemberRole.ProjectManager).Value!;
        var newPmProfile = EmployeeProfile.Create(
            newPmUserId,
            "NV002",
            "Nguyễn Văn Mới",
            "newpm@test.local",
            Guid.NewGuid(),
            Guid.NewGuid()).Value!;
        var oldPmProfile = EmployeeProfile.Create(
            oldPmId,
            "NV001",
            "Trần Văn Cũ",
            "oldpm@test.local",
            Guid.NewGuid(),
            Guid.NewGuid()).Value!;
        var newPmUser = (User)RuntimeHelpers.GetUninitializedObject(typeof(User));

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        projectRepo.Setup(r => r.GetMemberAsync(project.Id, oldPmId, It.IsAny<CancellationToken>())).ReturnsAsync(oldPmMember);
        projectRepo.Setup(r => r.GetMemberAsync(project.Id, newPmUserId, It.IsAny<CancellationToken>())).ReturnsAsync((ProjectMember?)null);
        ProjectMember? addedNewPmMember = null;
        projectRepo.Setup(r => r.AddMemberAsync(It.IsAny<ProjectMember>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectMember, CancellationToken>((m, _) => addedNewPmMember = m)
            .Returns(Task.CompletedTask);

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.GetByIdAsync(newPmUserId, It.IsAny<CancellationToken>())).ReturnsAsync(newPmUser);

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetByUserIdAsync(newPmUserId, It.IsAny<CancellationToken>())).ReturnsAsync(newPmProfile);
        empRepo.Setup(r => r.GetByUserIdAsync(oldPmId, It.IsAny<CancellationToken>())).ReturnsAsync(oldPmProfile);

        // 1. PM thường (không phải Admin) gọi ChangeProjectManager -> bị chặn 403 Project.ChangeManagerRequiresAdmin
        var pmUser = new Mock<ICurrentUser>();
        pmUser.Setup(u => u.UserId).Returns(oldPmId);
        pmUser.Setup(u => u.IsAdmin).Returns(false);

        var pmHandler = new ChangeProjectManagerCommandHandler(
            projectRepo.Object, userRepo.Object, empRepo.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, pmUser.Object, new Mock<IPublisher>().Object);

        var nonAdminRes = await pmHandler.Handle(new ChangeProjectManagerCommand(project.Id, newPmUserId), CancellationToken.None);
        Assert.True(nonAdminRes.IsFailure);
        Assert.Equal("Project.ChangeManagerRequiresAdmin", nonAdminRes.Error.Code);
        Assert.Equal(ErrorType.Forbidden, nonAdminRes.Error.Type);

        // 2. Admin gọi ChangeProjectManager -> thành công, PM mới thành ProjectManager, PM cũ giữ làm Developer, ghi Audit & phát event
        var adminUser = new Mock<ICurrentUser>();
        adminUser.Setup(u => u.UserId).Returns(adminId);
        adminUser.Setup(u => u.IsAdmin).Returns(true);

        var audit = new Mock<IAuditTrail>();
        var activity = new Mock<IActivityTrail>();
        var publisher = new Mock<IPublisher>();

        var adminHandler = new ChangeProjectManagerCommandHandler(
            projectRepo.Object, userRepo.Object, empRepo.Object,
            audit.Object, activity.Object,
            new Mock<IUnitOfWork>().Object, adminUser.Object, publisher.Object);

        var okRes = await adminHandler.Handle(new ChangeProjectManagerCommand(project.Id, newPmUserId), CancellationToken.None);
        Assert.True(okRes.IsSuccess);
        Assert.Equal(newPmUserId, project.ManagerId);
        Assert.True(oldPmMember.IsActive);
        Assert.Equal(ProjectMemberRole.Developer, oldPmMember.Role);
        Assert.NotNull(addedNewPmMember);
        Assert.Equal(newPmUserId, addedNewPmMember!.EmployeeId);
        Assert.Equal(ProjectMemberRole.ProjectManager, addedNewPmMember.Role);

        audit.Verify(a => a.RecordAsync(
            AuditModule.ProjectManagement, AuditEntityType.Project, project.Id, AuditAction.Update,
            It.Is<string>(s => s.Contains("Chuyển giao Quản lý dự án")),
            It.IsAny<object?>(), It.IsAny<object?>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.Publish(It.Is<ProjectMemberAddedEvent>(e => e.AddedUserId == newPmUserId), It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.Publish(It.Is<ProjectUpdatedEvent>(e => e.ProjectId == project.Id), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReportRepository_FixesScope_CancelledHealth_LateCompletion_AndToDateSymmetry()
    {
        await using var db = CreateInMemoryDb();

        var deptA = Department.Create("IT", "Phòng IT", "", true).Value!;
        var deptB = Department.Create("HR", "Phòng HR", "", true).Value!;
        db.Departments.AddRange(deptA, deptB);

        var pmUserId = Guid.NewGuid();
        var empAUserId = Guid.NewGuid();
        var empBUserId = Guid.NewGuid();

        var empA = EmployeeProfile.Create(empAUserId, "IT01", "Nhân viên IT", "it01@test.local", deptA.Id, Guid.NewGuid()).Value!;
        var empB = EmployeeProfile.Create(empBUserId, "HR01", "Nhân viên HR Ngoài Phạm Vi", "hr01@test.local", deptB.Id, Guid.NewGuid()).Value!;
        db.EmployeeProfiles.AddRange(empA, empB);

        // Dự án Active trong phạm vi IT + Dự án Cancelled quá hạn trong phạm vi IT
        var activeProj = Project.Create("P_IT", "Dự án IT", "", deptA.Id, pmUserId, DateTime.UtcNow.AddDays(-20), DateTime.UtcNow.AddDays(10), ProjectPriority.Medium).Value!;
        activeProj.Start();
        activeProj.AddMember(empAUserId);

        var cancelledProj = Project.Create("P_CAN", "Dự án Đã Hủy", "", deptA.Id, pmUserId, DateTime.UtcNow.AddDays(-30), DateTime.UtcNow.AddDays(-5), ProjectPriority.Low).Value!;
        cancelledProj.Cancel("Không còn nhu cầu");

        var otherDeptProj = Project.Create("P_HR", "Dự án HR", "", deptB.Id, Guid.NewGuid(), DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(10), ProjectPriority.Medium).Value!;
        otherDeptProj.Start();
        otherDeptProj.AddMember(empBUserId);

        db.Projects.AddRange(activeProj, cancelledProj, otherDeptProj);

        // Task hoàn thành TRỄ HẠN (DueDate cách đây 5 ngày, CompletedDate = hôm nay)
        var lateDoneTask = TaskItem.Create(activeProj.Id, Guid.NewGuid(), Guid.NewGuid(), "Task Hoàn Thành Trễ", "", TaskType.Task, TaskPriority.High, pmUserId, DateTime.UtcNow.AddDays(-10), DateTime.UtcNow.AddDays(-5)).Value!;
        lateDoneTask.AddAssignee(empAUserId, pmUserId);
        lateDoneTask.ChangeStatus(TaskStatusEnum.Done); // CompletedDate = UtcNow (> DueDate)
        db.TaskItems.Add(lateDoneTask);

        await db.SaveChangesAsync();

        var projectAccess = new Mock<IProjectAccessService>();
        projectAccess.Setup(a => a.ApplyScope(It.IsAny<IQueryable<Project>>()))
            .Returns((IQueryable<Project> q) => q.Where(p => p.DepartmentId == deptA.Id));

        var nonAdminUser = new Mock<ICurrentUser>();
        nonAdminUser.Setup(u => u.UserId).Returns(pmUserId);
        nonAdminUser.Setup(u => u.IsAdmin).Returns(false);

        var repo = new ReportRepository(db, projectAccess.Object, nonAdminUser.Object);
        var overview = await repo.GetReportOverviewAsync(new ReportFilterInput());

        // 1. Scope: non-Admin chỉ thấy phòng IT và nhân viên IT (không lộ phòng HR và nhân viên HR)
        Assert.Single(overview.DepartmentPerformance);
        Assert.Equal("IT", overview.DepartmentPerformance[0].DepartmentCode);
        Assert.Single(overview.EmployeePerformance);
        Assert.Equal("IT01", overview.EmployeePerformance[0].EmployeeCode);

        // 2. Cancelled quá hạn: HealthStatus = "Cancelled", KHÔNG bị tính vào BehindProjects
        var cancelledReport = overview.ProjectProgress.Single(p => p.ProjectCode == "P_CAN");
        Assert.Equal("Cancelled", cancelledReport.HealthStatus);
        Assert.Equal(0, overview.KpiSummary.BehindProjects);

        // 3. Hoàn thành 100% nhưng trễ hạn -> KHÔNG được đánh giá "Xuất sắc"
        var empReport = overview.EmployeePerformance[0];
        Assert.Equal(100, empReport.CompletionRate);
        Assert.NotEqual("Xuất sắc", empReport.Evaluation);
        Assert.Contains("hoàn thành trễ", empReport.Evaluation, StringComparison.OrdinalIgnoreCase);

        // 4. ToDate symmetry: lọc ToDate = hôm nay vẫn lấy được task
        var filtered = await repo.GetReportOverviewAsync(new ReportFilterInput(ToDate: DateTime.UtcNow.Date));
        Assert.Equal(1, filtered.KpiSummary.TotalTasks);
    }

    [Fact]
    public async Task SessionManagement_BlocksNonAdmin_AtBothHandlerAndController()
    {
        var nonAdmin = new Mock<ICurrentUser>();
        nonAdmin.Setup(u => u.UserId).Returns(Guid.NewGuid());
        nonAdmin.Setup(u => u.IsAdmin).Returns(false);

        var handler = new GetSessionManagementQueryHandler(
            new Mock<IUserSessionRepository>().Object,
            nonAdmin.Object);

        var res = await handler.Handle(new GetSessionManagementQuery(), CancellationToken.None);
        Assert.True(res.IsFailure);
        Assert.Equal(ErrorType.Forbidden, res.Error.Type);

        var getSessionsMethod = typeof(SessionManagementController).GetMethod(nameof(SessionManagementController.GetSessions))!;
        var policyAttrs = getSessionsMethod.GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .OfType<AuthorizeAttribute>()
            .Where(a => !string.IsNullOrWhiteSpace(a.Policy))
            .Select(a => a.Policy!)
            .ToList();
        Assert.Contains(PermissionConstants.Auth.ViewActiveSession, policyAttrs);
    }
}
