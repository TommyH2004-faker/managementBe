using System.Security.Claims;
using EnterpriseTaskManagement.API.Common.Authorization;
using EnterpriseTaskManagement.API.Controllers;
using EnterpriseTaskManagement.API.Controllers.AuditLogController;
using EnterpriseTaskManagement.API.Controllers.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Authorization.Permissions.Queries.GetPermissions;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.Auth.Sessions.Queries.GetSessionManagement;
using EnterpriseTaskManagement.Application.Features.Permissions.GetPermissionById;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetCustomReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetDepartmentPerformanceReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetEmployeePerformanceReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetProjectProgressReport;
using EnterpriseTaskManagement.Application.Features.Reports.Queries.GetTasksOverTimeReport;
using EnterpriseTaskManagement.Application.Features.Roles.GetRoles;
using EnterpriseTaskManagement.Application.Features.Roles.Queries.GetRolePermission;
using EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;
using EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogByIdQuery;
using EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogFiltersQuery;
using EnterpriseTaskManagement.Application.Handle.AuditLogs.Queries.GetAuditLogStatsQuery;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.BulkImportEmployees;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.ChangePosition;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.InviteUser;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetAllEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPendingAccounts;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.CheckPositionCodeExistQueries;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetAllPosition;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionByCode;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPositionById;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserPermissionsQuery;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserQuery;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserRoleQueries;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.Identity.Users.Queries.GetUsers;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class AuthorizationAndMemberTests
{
    private static Project CreateActiveProject(Guid managerId)
    {
        var project = Project.Create("P2", "Dự án B", "Desc", Guid.NewGuid(), managerId, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(30), ProjectPriority.Medium).Value!;
        project.Start();
        return project;
    }

    [Fact]
    public async Task RemoveProjectMember_WithoutPermission_ReturnsForbidden()
    {
        var managerId = Guid.NewGuid();
        var randomEmployeeId = Guid.NewGuid();
        var targetMemberId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(randomEmployeeId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo.Object, new Mock<ITaskAssignmentRepository>().Object, new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, new Mock<IPublisher>().Object);

        var result = await handler.Handle(new RemoveProjectMemberCommand(project.Id, targetMemberId), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("ProjectMember.RemoveForbidden", result.Error.Code);
    }

    [Fact]
    public async Task RemoveProjectMember_TargetIsManager_ReturnsCannotRemoveManager()
    {
        var managerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(adminId);
        currentUser.Setup(u => u.IsAdmin).Returns(true);

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo.Object, new Mock<ITaskAssignmentRepository>().Object, new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, new Mock<IPublisher>().Object);

        var result = await handler.Handle(new RemoveProjectMemberCommand(project.Id, managerId), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Project.CannotRemoveManager", result.Error.Code);
    }

    [Fact]
    public async Task RemoveProjectMember_WithActiveTasks_UnassignsAndPublishesTaskUnassignedEvent()
    {
        var managerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);
        var member = ProjectMember.Create(project.Id, memberId).Value!;
        var task = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "API Auth", "", TaskType.Task, TaskPriority.High, managerId, null, null).Value!;
        var assignment = TaskAssignment.Create(task.Id, memberId, managerId).Value!;

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        projectRepo.Setup(r => r.GetMemberAsync(project.Id, memberId, It.IsAny<CancellationToken>())).ReturnsAsync(member);

        var assignRepo = new Mock<ITaskAssignmentRepository>();
        assignRepo.Setup(r => r.GetActiveByProjectAndAssigneeAsync(project.Id, memberId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskAssignment> { assignment });

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var publisher = new Mock<IPublisher>();

        var handler = new RemoveProjectMemberCommandHandler(
            projectRepo.Object, assignRepo.Object, taskRepo.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object, new Mock<IUnitOfWork>().Object,
            currentUser.Object, publisher.Object);

        // Còn task chưa xong mà không truyền TaskAction -> từ chối 409 Conflict bắt buộc chọn phương án
        var missingActionResult = await handler.Handle(new RemoveProjectMemberCommand(project.Id, memberId), CancellationToken.None);
        Assert.True(missingActionResult.IsFailure);
        Assert.Equal("ProjectMember.IncompleteTasksResolutionRequired", missingActionResult.Error.Code);

        // Khi chọn phương án Unassign -> gỡ thành viên + hủy phân công task + bắn sự kiện
        var result = await handler.Handle(new RemoveProjectMemberCommand(project.Id, memberId, "Unassign"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(member.IsActive);
        Assert.False(assignment.IsActive);

        publisher.Verify(p => p.Publish(It.Is<ProjectMemberRemovedEvent>(e => e.RemovedUserId == memberId), It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.Publish(
            It.Is<TaskUnassignedEvent>(e => e.TaskId == task.Id && e.NotifyOwnersOnly && e.RemovedMemberUserId == memberId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateTask_AssigneeCannotChangeTitleOrDueDate_ReporterCan()
    {
        var managerId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var project = CreateActiveProject(managerId);
        var originalDue = DateTime.UtcNow.AddDays(10).Date;
        var task = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Old Title", "Old Desc", TaskType.Task, TaskPriority.Medium, reporterId, DateTime.UtcNow.Date, originalDue).Value!;
        task.AddAssignee(assigneeId, reporterId);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var access = new Mock<IProjectAccessService>();
        access.Setup(a => a.EnsureMemberOrManagerAsync(project.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Result.Success());

        var schedule = new Mock<ITaskScheduleValidator>();
        schedule.Setup(s => s.ValidateTaskScheduleAsync(project, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), false, task.Id, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<string>>(Array.Empty<string>()));

        // 1. Assignee sửa Title + DueDate -> Forbidden
        var assigneeUser = new Mock<ICurrentUser>();
        assigneeUser.Setup(u => u.UserId).Returns(assigneeId);
        assigneeUser.Setup(u => u.IsAdmin).Returns(false);

        var assigneeHandler = new UpdateTaskCommandHandler(
            taskRepo.Object, projectRepo.Object, access.Object, schedule.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, assigneeUser.Object, new Mock<IPublisher>().Object);

        var assigneeResult = await assigneeHandler.Handle(
            new UpdateTaskCommand(task.Id, "Hacked Title", "Old Desc", TaskPriority.High, task.StartDate, originalDue.AddDays(3)),
            CancellationToken.None);

        Assert.True(assigneeResult.IsFailure);
        Assert.Equal("Task.FieldUpdateForbidden", assigneeResult.Error.Code);
        Assert.Contains("tiêu đề", assigneeResult.Error.Description);
        Assert.Contains("hạn chót", assigneeResult.Error.Description);

        // 2. Reporter sửa Title + DueDate -> OK
        var reporterUser = new Mock<ICurrentUser>();
        reporterUser.Setup(u => u.UserId).Returns(reporterId);
        reporterUser.Setup(u => u.IsAdmin).Returns(false);

        var publisher = new Mock<IPublisher>();
        var reporterHandler = new UpdateTaskCommandHandler(
            taskRepo.Object, projectRepo.Object, access.Object, schedule.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, reporterUser.Object, publisher.Object);

        var reporterResult = await reporterHandler.Handle(
            new UpdateTaskCommand(task.Id, "New Title", "New Desc", TaskPriority.High, task.StartDate, originalDue.AddDays(3)),
            CancellationToken.None);

        Assert.True(reporterResult.IsSuccess);
        Assert.Equal("New Title", task.Title);
        // Đổi nhiều trường nhưng chỉ phát ĐÚNG 1 TaskUpdatedEvent
        publisher.Verify(p => p.Publish(It.IsAny<TaskUpdatedEvent>(), It.IsAny<CancellationToken>()), Times.Once);

        // 3. S4: Task đã quá hạn -> Reporter VẪN được phép gia hạn DueDate (không còn Task.DueDateLocked)
        var overdueTask = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Overdue Task", "Desc", TaskType.Task, TaskPriority.Medium,
            reporterId, DateTime.UtcNow.Date.AddDays(-10), DateTime.UtcNow.Date.AddDays(-2)).Value!;
        overdueTask.AddAssignee(assigneeId, reporterId);
        taskRepo.Setup(r => r.GetByIdAsync(overdueTask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(overdueTask);
        schedule.Setup(s => s.ValidateTaskScheduleAsync(project, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), false, overdueTask.Id, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<string>>(Array.Empty<string>()));

        var extendByReporter = await reporterHandler.Handle(
            new UpdateTaskCommand(overdueTask.Id, overdueTask.Title, overdueTask.Description, overdueTask.Priority, overdueTask.StartDate, DateTime.UtcNow.Date.AddDays(5)),
            CancellationToken.None);
        Assert.True(extendByReporter.IsSuccess);

        // Assignee cố gia hạn task quá hạn vẫn bị chặn Task.FieldUpdateForbidden
        var extendByAssignee = await assigneeHandler.Handle(
            new UpdateTaskCommand(overdueTask.Id, overdueTask.Title, overdueTask.Description, overdueTask.Priority, overdueTask.StartDate, DateTime.UtcNow.Date.AddDays(6)),
            CancellationToken.None);
        Assert.True(extendByAssignee.IsFailure);
        Assert.Equal("Task.FieldUpdateForbidden", extendByAssignee.Error.Code);
    }

    [Fact]
    public void AdminQueriesCommandsAndControllers_EnforcePermissionAttributesAndPolicies()
    {
        var expectedAttributes = new (Type RequestType, string ExpectedPermission)[]
        {
            (typeof(GetUsersQuery), PermissionConstants.User.View),
            (typeof(GetUserPermissionsQuery), PermissionConstants.User.View),
            (typeof(GetUserRolesQuery), PermissionConstants.User.View),
            (typeof(CreateUserCommand), PermissionConstants.User.Create),
            (typeof(GetRolesQuery), PermissionConstants.Role.View),
            (typeof(GetRolePermissionsQuery), PermissionConstants.Role.View),
            (typeof(GetPermissionsQuery), PermissionConstants.Permission.View),
            (typeof(GetPermissionByIdQuery), PermissionConstants.Permission.View),
            (typeof(GetAuditLogByIdQuery), PermissionConstants.AuditLog.View),
            (typeof(GetAuditLogFiltersQuery), PermissionConstants.AuditLog.View),
            (typeof(GetAuditLogStatsQuery), PermissionConstants.AuditLog.View),
            (typeof(GetSessionManagementQuery), PermissionConstants.Auth.ViewActiveSession),
            (typeof(BulkImportEmployeesCommand), PermissionConstants.Employee.Create),
            (typeof(ChangePositionCommand), PermissionConstants.User.ChangePosition),
            (typeof(InviteUserCommand), PermissionConstants.User.Create),
            (typeof(GetAllEmployeesQuery), PermissionConstants.Employee.View),
            (typeof(GetPendingAccountsQuery), PermissionConstants.Employee.Create),
            (typeof(CheckPositionCodeExistsQuery), PermissionConstants.Position.View),
            (typeof(GetAllPositionsQuery), PermissionConstants.Position.View),
            (typeof(GetPositionByCodeQuery), PermissionConstants.Position.View),
            (typeof(GetPositionByIdQuery), PermissionConstants.Position.View),
            (typeof(GetCustomReportQuery), PermissionConstants.Report.View),
            (typeof(GetDepartmentPerformanceReportQuery), PermissionConstants.Report.View),
            (typeof(GetEmployeePerformanceReportQuery), PermissionConstants.Report.View),
            (typeof(GetProjectProgressReportQuery), PermissionConstants.Report.View),
            (typeof(GetTasksOverTimeReportQuery), PermissionConstants.Report.View),
        };

        foreach (var (requestType, expectedPerm) in expectedAttributes)
        {
            var attrs = Attribute.GetCustomAttributes(requestType, typeof(AuthorizePermissionAttribute))
                .OfType<AuthorizePermissionAttribute>()
                .Select(a => a.Permission)
                .ToList();
            Assert.Contains(expectedPerm, attrs);
        }

        // Xác minh Policy trên Controller quản trị chính
        var getUsersPolicy = typeof(UserPermissionsController).GetMethod(nameof(UserPermissionsController.GetUsers))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Select(a => a.Policy);
        Assert.Contains(PermissionConstants.User.View, getUsersPolicy);

        var getRolesPolicy = typeof(RoleController).GetMethod(nameof(RoleController.GetRoles))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Select(a => a.Policy);
        Assert.Contains(PermissionConstants.Role.View, getRolesPolicy);

        var getPermsPolicy = typeof(PermissionController).GetMethod(nameof(PermissionController.GetPermissions))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Select(a => a.Policy);
        Assert.Contains(PermissionConstants.Permission.View, getPermsPolicy);

        var auditCtrlPolicy = typeof(AuditLogController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Select(a => a.Policy);
        Assert.Contains(PermissionConstants.AuditLog.View, auditCtrlPolicy);

        var reportCtrlPolicy = typeof(ReportsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).OfType<AuthorizeAttribute>().Select(a => a.Policy);
        Assert.Contains(PermissionConstants.Report.View, reportCtrlPolicy);
    }

    [Fact]
    public async Task AuthorizationBehavior_BlocksEmployee_OnGetUsersAndGetRolesQueries()
    {
        var employeePrincipal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Name, "nv1"), new Claim(ClaimTypes.Role, "EMPLOYEE") },
            "TestJwt"));

        var httpAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = employeePrincipal }
        };

        var checker = new Mock<IPermissionChecker>();
        checker.Setup(c => c.HasPermissionAsync(employeePrincipal, PermissionConstants.User.View)).ReturnsAsync(false);
        checker.Setup(c => c.HasPermissionAsync(employeePrincipal, PermissionConstants.Role.View)).ReturnsAsync(false);

        var usersBehavior = new AuthorizationBehavior<GetUsersQuery, Result<PagedList<UserListResponse>>>(
            httpAccessor, checker.Object, new Mock<ILogger<AuthorizationBehavior<GetUsersQuery, Result<PagedList<UserListResponse>>>>>().Object);

        var nextCalled = false;
        var usersRes = await usersBehavior.Handle(
            new GetUsersQuery(),
            _ => { nextCalled = true; return Task.FromResult<Result<PagedList<UserListResponse>>>(null!); },
            CancellationToken.None);

        Assert.False(nextCalled);
        Assert.True(usersRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, usersRes.Error.Type);

        var rolesBehavior = new AuthorizationBehavior<GetRolesQuery, Result<PagedList<RoleResponse>>>(
            httpAccessor, checker.Object, new Mock<ILogger<AuthorizationBehavior<GetRolesQuery, Result<PagedList<RoleResponse>>>>>().Object);

        var rolesRes = await rolesBehavior.Handle(
            new GetRolesQuery(),
            _ => { nextCalled = true; return Task.FromResult<Result<PagedList<RoleResponse>>>(null!); },
            CancellationToken.None);

        Assert.False(nextCalled);
        Assert.True(rolesRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, rolesRes.Error.Type);
    }
}
