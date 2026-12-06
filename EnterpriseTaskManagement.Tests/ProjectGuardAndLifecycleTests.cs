using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.UpdateProject;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;
using Moq;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Tests;

public sealed class ProjectGuardAndLifecycleTests
{
    private static Project CreateProject(ProjectStatus status, DateTime? startDate = null, DateTime? endDate = null, Guid? managerId = null)
    {
        var start = startDate ?? DateTime.UtcNow.AddDays(-10);
        var end = endDate ?? DateTime.UtcNow.AddDays(20);
        var project = Project.Create("PRJ01", "Dự án Test", "Mô tả", Guid.NewGuid(), managerId ?? Guid.NewGuid(), start, end, ProjectPriority.Medium).Value!;

        if (status == ProjectStatus.Active)
            project.Start();
        else if (status == ProjectStatus.OnHold)
        {
            project.Start();
            project.PutOnHold("Tạm dừng");
        }
        else if (status == ProjectStatus.Completed)
        {
            project.Start();
            project.Complete();
        }
        else if (status == ProjectStatus.Cancelled)
        {
            project.Cancel("Hủy");
        }

        return project;
    }

    [Theory]
    // Planning: mọi thao tác được phép (UpdateProject chỉ Admin/PM)
    [InlineData(ProjectStatus.Planning, ProjectOperation.CreateOrImportTask, false, true)]
    [InlineData(ProjectStatus.Planning, ProjectOperation.ModifyTask, false, true)]
    [InlineData(ProjectStatus.Planning, ProjectOperation.MoveTask, false, true)]
    [InlineData(ProjectStatus.Planning, ProjectOperation.ManageMembers, true, true)]
    [InlineData(ProjectStatus.Planning, ProjectOperation.UpdateProject, true, true)]
    [InlineData(ProjectStatus.Planning, ProjectOperation.UpdateProject, false, false)]
    // Active (chưa quá hạn): mọi thao tác được phép (UpdateProject chỉ Admin/PM)
    [InlineData(ProjectStatus.Active, ProjectOperation.CreateOrImportTask, false, true)]
    [InlineData(ProjectStatus.Active, ProjectOperation.ModifyTask, false, true)]
    [InlineData(ProjectStatus.Active, ProjectOperation.MoveTask, false, true)]
    [InlineData(ProjectStatus.Active, ProjectOperation.ManageMembers, true, true)]
    [InlineData(ProjectStatus.Active, ProjectOperation.UpdateProject, true, true)]
    // OnHold: chặn Create/Import/Modify/Move; cho phép Admin/PM ManageMembers & UpdateProject
    [InlineData(ProjectStatus.OnHold, ProjectOperation.CreateOrImportTask, true, false)]
    [InlineData(ProjectStatus.OnHold, ProjectOperation.ModifyTask, true, false)]
    [InlineData(ProjectStatus.OnHold, ProjectOperation.MoveTask, true, false)]
    [InlineData(ProjectStatus.OnHold, ProjectOperation.ManageMembers, true, true)]
    [InlineData(ProjectStatus.OnHold, ProjectOperation.ManageMembers, false, false)]
    [InlineData(ProjectStatus.OnHold, ProjectOperation.UpdateProject, true, true)]
    [InlineData(ProjectStatus.OnHold, ProjectOperation.UpdateProject, false, false)]
    // Completed: chặn TẤT CẢ kể cả Admin (muốn sửa phải Reopen)
    [InlineData(ProjectStatus.Completed, ProjectOperation.CreateOrImportTask, true, false)]
    [InlineData(ProjectStatus.Completed, ProjectOperation.ModifyTask, true, false)]
    [InlineData(ProjectStatus.Completed, ProjectOperation.MoveTask, true, false)]
    [InlineData(ProjectStatus.Completed, ProjectOperation.ManageMembers, true, false)]
    [InlineData(ProjectStatus.Completed, ProjectOperation.UpdateProject, true, false)]
    // Cancelled: chặn TẤT CẢ kể cả Admin
    [InlineData(ProjectStatus.Cancelled, ProjectOperation.CreateOrImportTask, true, false)]
    [InlineData(ProjectStatus.Cancelled, ProjectOperation.ModifyTask, true, false)]
    [InlineData(ProjectStatus.Cancelled, ProjectOperation.MoveTask, true, false)]
    [InlineData(ProjectStatus.Cancelled, ProjectOperation.ManageMembers, true, false)]
    [InlineData(ProjectStatus.Cancelled, ProjectOperation.UpdateProject, true, false)]
    public void ProjectGuard_Matrix_EnforcesEveryStatusAndOperation(
        ProjectStatus status,
        ProjectOperation operation,
        bool isAdminOrManager,
        bool expectedSuccess)
    {
        var project = CreateProject(status);
        var result = ProjectGuard.EnsureAllowed(project, operation, isAdminOrManager);
        Assert.Equal(expectedSuccess, result.IsSuccess);
    }

    [Fact]
    public void ProjectGuard_ActiveAndExpired_AllowsCreateImportWithWarning_AndClosedMessageGuidesAdminReopen()
    {
        var expiredProject = CreateProject(ProjectStatus.Active, DateTime.UtcNow.AddDays(-20), DateTime.UtcNow.AddDays(-2));

        // S5: Active quá hạn vẫn cho phép Create/Import kèm cảnh báo
        var createResult = ProjectGuard.EnsureAllowed(expiredProject, ProjectOperation.CreateOrImportTask, true);
        var warnings = ProjectGuard.GetWarnings(expiredProject, ProjectOperation.CreateOrImportTask);
        var moveResult = ProjectGuard.EnsureAllowed(expiredProject, ProjectOperation.MoveTask, false);
        var extendResult = ProjectGuard.EnsureAllowed(expiredProject, ProjectOperation.UpdateProject, true);

        Assert.True(createResult.IsSuccess);
        Assert.NotEmpty(warnings);
        Assert.Contains("quá hạn", warnings[0], StringComparison.OrdinalIgnoreCase);
        Assert.True(moveResult.IsSuccess);
        Assert.True(extendResult.IsSuccess);

        // S6: Completed / Cancelled chặn chỉnh sửa kèm hướng dẫn Mở lại (Reopen)
        var completedProject = CreateProject(ProjectStatus.Completed);
        var completedCheck = ProjectGuard.EnsureAllowed(completedProject, ProjectOperation.UpdateProject, isAdminOrManager: true);
        Assert.True(completedCheck.IsFailure);
        Assert.Equal("Project.ClosedBlocked", completedCheck.Error.Code);
        Assert.Contains("Mở lại (Reopen)", completedCheck.Error.Description);

        var cancelledProject = CreateProject(ProjectStatus.Cancelled);
        var cancelledCheck = ProjectGuard.EnsureAllowed(cancelledProject, ProjectOperation.CreateOrImportTask, isAdminOrManager: true);
        Assert.True(cancelledCheck.IsFailure);
        Assert.Equal("Project.ClosedBlocked", cancelledCheck.Error.Code);
        Assert.Contains("Mở lại (Reopen)", cancelledCheck.Error.Description);
    }

    [Fact]
    public void TaskStatusMapper_MapsValidColumnTypes_AndRejectsUnsupported()
    {
        Assert.Equal(TaskStatusEnum.Todo, TaskStatusMapper.FromColumnType(ColumnType.Todo).Value);
        Assert.Equal(TaskStatusEnum.InProgress, TaskStatusMapper.FromColumnType(ColumnType.InProgress).Value);
        Assert.Equal(TaskStatusEnum.Review, TaskStatusMapper.FromColumnType(ColumnType.Review).Value);
        Assert.Equal(TaskStatusEnum.Done, TaskStatusMapper.FromColumnType(ColumnType.Done).Value);

        var invalid = TaskStatusMapper.FromColumnType((ColumnType)99);
        Assert.True(invalid.IsFailure);
        Assert.Equal("Kanban.UnsupportedColumnType", invalid.Error.Code);
    }

    [Fact]
    public async Task CreateProject_AutomaticallyAddsManagerToProjectMembers_AndNotifiesMembers()
    {
        var managerId = Guid.NewGuid();
        var creatorId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var deptId = Guid.NewGuid();

        var dept = Department.Create("IT", "Công nghệ thông tin", "Phòng IT", true).Value!;
        Project? savedProject = null;

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.ExistsByCodeAsync("PRJ99", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        projectRepo.Setup(r => r.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()))
            .Callback<Project, CancellationToken>((p, _) => savedProject = p)
            .Returns(Task.CompletedTask);
        projectRepo.Setup(r => r.GetDetailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProjectDetail { Id = Guid.NewGuid(), Code = "PRJ99", Name = "New Project" });

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.GetByIdAsync(deptId, It.IsAny<CancellationToken>())).ReturnsAsync(dept);

        var boardRepo = new Mock<IKanbanBoardRepository>();
        var audit = new Mock<IAuditTrail>();
        var activity = new Mock<IActivityTrail>();
        var uow = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(creatorId);
        var publisher = new Mock<IPublisher>();

        var handler = new CreateProjectCommandHandler(
            projectRepo.Object, deptRepo.Object, boardRepo.Object, audit.Object, activity.Object,
            uow.Object, currentUser.Object, publisher.Object);

        // ManagerId KHÔNG có trong MemberIds đầu vào
        var cmd = new CreateProjectCommand(
            "PRJ99", "New Project", "Desc", deptId, managerId,
            new[] { memberId },
            DateTime.UtcNow, DateTime.UtcNow.AddDays(30), ProjectPriority.High);

        var result = await handler.Handle(cmd, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(savedProject);
        var pmMember = savedProject!.Members.FirstOrDefault(m => m.EmployeeId == managerId);
        Assert.NotNull(pmMember);
        Assert.True(pmMember!.IsActive);
        Assert.Equal(ProjectMemberRole.ProjectManager, pmMember.Role);
        Assert.Contains(savedProject.Members, m => m.EmployeeId == memberId && m.IsActive);

        // Phải bắn PROJECT_MEMBER_ADDED cho cả memberId và managerId (vì cả 2 đều khác creatorId)
        publisher.Verify(p => p.Publish(It.IsAny<ProjectMemberAddedEvent>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ChangeProjectStatus_Complete_BlocksWhenIncompleteTasks_AllowsWithForceAndAudit()
    {
        var managerId = Guid.NewGuid();
        var project = CreateProject(ProjectStatus.Active, managerId: managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.CountIncompleteTasksAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(4);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var activity = new Mock<IActivityTrail>();
        var handler = new ChangeProjectStatusCommandHandler(
            projectRepo.Object, taskRepo.Object,
            new Mock<IAuditTrail>().Object, activity.Object,
            new Mock<IUnitOfWork>().Object, currentUser.Object, new Mock<IPublisher>().Object);

        // 1. Không force -> phải bị chặn
        var failRes = await handler.Handle(new ChangeProjectStatusCommand(project.Id, "complete", Force: false), CancellationToken.None);
        Assert.True(failRes.IsFailure);
        Assert.Equal("Project.IncompleteTasksExist", failRes.Error.Code);

        // 2. Có force = true bởi PM -> thành công + ghi ActivityTrail số task tồn đọng
        var okRes = await handler.Handle(new ChangeProjectStatusCommand(project.Id, "complete", Force: true), CancellationToken.None);
        Assert.True(okRes.IsSuccess);
        Assert.Equal(ProjectStatus.Completed, project.Status);
        activity.Verify(a => a.RecordAsync(
            ActivityType.ProjectStatusChanged,
            project.Id,
            It.Is<string>(s => s.Contains("4")),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeProjectStatus_ReopenByPmSucceeds_WhileEmployeeReturnsForbidden403()
    {
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();
        var project = CreateProject(ProjectStatus.Cancelled, managerId: managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        // 1. Nhân viên thường (không phải PM / Trưởng phòng / Admin) mở lại dự án -> bị chặn 403
        var empCurrentUser = new Mock<ICurrentUser>();
        empCurrentUser.Setup(u => u.UserId).Returns(employeeId);
        empCurrentUser.Setup(u => u.IsAdmin).Returns(false);

        var empHandler = new ChangeProjectStatusCommandHandler(
            projectRepo.Object, new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, empCurrentUser.Object, new Mock<IPublisher>().Object);

        var empRes = await empHandler.Handle(new ChangeProjectStatusCommand(project.Id, "reopen"), CancellationToken.None);
        Assert.True(empRes.IsFailure);
        Assert.Equal("Project.StatusChangeForbidden", empRes.Error.Code);
        Assert.Equal(Domain.Enums.ErrorType.Forbidden, empRes.Error.Type);

        // 2. Quản lý dự án (Manager) khởi động lại dự án đã Cancelled -> thành công chuyển về Active & AllowedActions có "reopen"
        var allowedWhenCancelled = ProjectPolicy.GetAllowedActions(ProjectStatus.Cancelled, isAdmin: false, isManager: true);
        Assert.Contains("reopen", allowedWhenCancelled);

        var pmCurrentUser = new Mock<ICurrentUser>();
        pmCurrentUser.Setup(u => u.UserId).Returns(managerId);
        pmCurrentUser.Setup(u => u.IsAdmin).Returns(false);

        var pmHandler = new ChangeProjectStatusCommandHandler(
            projectRepo.Object, new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, pmCurrentUser.Object, new Mock<IPublisher>().Object);

        var pmRes = await pmHandler.Handle(new ChangeProjectStatusCommand(project.Id, "reopen"), CancellationToken.None);
        Assert.True(pmRes.IsSuccess);
        Assert.Equal(ProjectStatus.Active, project.Status);

        // Xác nhận ProjectAccessDenied trả chuẩn 403 Forbidden ("Project.AccessDenied") ngay lập tức khi không còn là thành viên dự án
        Assert.Equal("Project.AccessDenied", Domain.Common.Results.Errors.ProjectErrors.ProjectAccessDenied.Code);
        Assert.Equal(Domain.Enums.ErrorType.Forbidden, Domain.Common.Results.Errors.ProjectErrors.ProjectAccessDenied.Type);
    }
}
