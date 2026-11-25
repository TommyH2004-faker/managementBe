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

        // S6: Completed / Cancelled chặn Admin kèm hướng dẫn Mở lại (Reopen)
        var completedProject = CreateProject(ProjectStatus.Completed);
        var completedCheck = ProjectGuard.EnsureAllowed(completedProject, ProjectOperation.UpdateProject, isAdminOrManager: true);
        Assert.True(completedCheck.IsFailure);
        Assert.Equal("Project.ClosedBlocked", completedCheck.Error.Code);
        Assert.Contains("Admin vui lòng Mở lại", completedCheck.Error.Description);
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
    public async Task UpdateProject_ChangingManagerId_AutomaticallyAddsNewManagerAsProjectMember()
    {
        var oldManagerId = Guid.NewGuid();
        var newManagerId = Guid.NewGuid();
        var project = CreateProject(ProjectStatus.Active, managerId: oldManagerId);

        ProjectMember? addedMember = null;
        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        projectRepo.Setup(r => r.GetMemberAsync(project.Id, newManagerId, It.IsAny<CancellationToken>())).ReturnsAsync((ProjectMember?)null);
        projectRepo.Setup(r => r.AddMemberAsync(It.IsAny<ProjectMember>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectMember, CancellationToken>((m, _) => addedMember = m)
            .Returns(Task.CompletedTask);

        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.CountTasksBeforeStartDateAsync(project.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);
        taskRepo.Setup(r => r.CountTasksExceedingEndDateAsync(project.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(oldManagerId);
        currentUser.Setup(u => u.IsAdmin).Returns(true);

        var handler = new UpdateProjectCommandHandler(
            projectRepo.Object, taskRepo.Object, currentUser.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, new Mock<IPublisher>().Object);

        var res = await handler.Handle(
            new UpdateProjectCommand(project.Id, project.Name, project.Description, project.StartDate, project.EndDate, project.Priority, newManagerId),
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Equal(newManagerId, project.ManagerId);
        Assert.NotNull(addedMember);
        Assert.Equal(ProjectMemberRole.ProjectManager, addedMember!.Role);
        Assert.True(addedMember.IsActive);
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
    public async Task ChangeProjectStatus_ReopenByPm_ReturnsForbidden403_AndProjectAccessDeniedUsesNotFound404()
    {
        var managerId = Guid.NewGuid();
        var project = CreateProject(ProjectStatus.Completed, managerId: managerId);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(managerId);
        currentUser.Setup(u => u.IsAdmin).Returns(false);

        var handler = new ChangeProjectStatusCommandHandler(
            projectRepo.Object, new Mock<ITaskItemRepository>().Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object, currentUser.Object, new Mock<IPublisher>().Object);

        var res = await handler.Handle(new ChangeProjectStatusCommand(project.Id, "reopen"), CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Project.ReopenRequiresAdmin", res.Error.Code);
        Assert.Equal(Domain.Enums.ErrorType.Forbidden, res.Error.Type);

        // Xác nhận ProjectAccessDenied cố ý trả 404 NotFound (giữ code "Project.NotFound") để ẩn sự tồn tại dự án với người ngoài
        Assert.Equal("Project.NotFound", Domain.Common.Results.Errors.ProjectErrors.ProjectAccessDenied.Code);
        Assert.Equal(Domain.Enums.ErrorType.NotFound, Domain.Common.Results.Errors.ProjectErrors.ProjectAccessDenied.Type);
    }
}
