using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Features.AIChat.Interfaces;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.RemindCalendarTask;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarAiSummary;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarSummary;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarTasks;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetCalendarWorkload;
using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar.GetUnscheduledTasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using EnterpriseTaskManagement.Infrastructure.Repositories;
using EnterpriseTaskManagement.Infrastructure.Security;
using EnterpriseTaskManagement.Infrastructure.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class CalendarRoleAndOverlapTests
{
    private static ApplicationDbContext CreateInMemoryDb(ICurrentUser currentUser)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_calendar_stage2_{Guid.NewGuid():N}")
            .Options;

        return new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            currentUser);
    }

    private static Project CreateProject(
        string code,
        string name,
        Guid managerId,
        ProjectStatus status = ProjectStatus.Active)
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2027, 12, 31, 0, 0, 0, DateTimeKind.Utc);
        var p = Project.Create(code, name, "", Guid.NewGuid(), managerId, start, end, ProjectPriority.Medium).Value!;

        if (status == ProjectStatus.Active)
        {
            p.Start();
        }
        else if (status == ProjectStatus.Cancelled)
        {
            p.Cancel("Hủy dự án kiểm thử");
        }

        return p;
    }

    [Fact]
    public async Task OverlapFilter_ReturnsCrossMonthSpan_ExcludesArchivedAndCancelled_AndSeparatesUnscheduled()
    {
        var adminId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(adminId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(true);

        await using var db = CreateInMemoryDb(currentUser.Object);

        var activeProj = CreateProject("ACT", "Dự án Đang Chạy", adminId, ProjectStatus.Active);
        var cancelledProj = CreateProject("CAN", "Dự án Đã Hủy", adminId, ProjectStatus.Cancelled);

        // Task kéo dài từ 25/10/2026 -> 05/12/2026: phải xuất hiện khi xem tháng 11 (01/11 -> 30/11)
        var crossMonthTask = TaskItem.Create(
            activeProj.Id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Việc xuyên tháng 10-12",
            "Kiểm thử điều kiện giao nhau",
            TaskType.Task,
            TaskPriority.High,
            adminId,
            new DateTime(2026, 10, 25, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc)).Value!;

        // Task đã lưu trữ (IsArchived) trong tháng 11: phải bị loại
        var archivedTask = TaskItem.Create(
            activeProj.Id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Việc đã lưu trữ",
            "",
            TaskType.Task,
            TaskPriority.Medium,
            adminId,
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc)).Value!;
        archivedTask.Archive();

        // Task thuộc dự án đã hủy: phải bị loại
        var cancelledProjTask = TaskItem.Create(
            cancelledProj.Id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Việc của dự án hủy",
            "",
            TaskType.Task,
            TaskPriority.Low,
            adminId,
            new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 14, 0, 0, 0, DateTimeKind.Utc)).Value!;

        // Task không có cả StartDate lẫn DueDate: tách sang /unscheduled, không hiện trong /tasks
        var undatedTask = TaskItem.Create(
            activeProj.Id,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Việc chưa xếp lịch",
            "",
            TaskType.Task,
            TaskPriority.Medium,
            adminId,
            null,
            null).Value!;

        db.Projects.AddRange(activeProj, cancelledProj);
        db.TaskItems.AddRange(crossMonthTask, archivedTask, cancelledProjTask, undatedTask);
        await db.SaveChangesAsync();

        var accessService = new ProjectAccessService(db, currentUser.Object);
        var repo = new CalendarRepository(db, accessService);

        var tasksHandler = new GetCalendarTasksQueryHandler(repo, currentUser.Object);
        var novResult = await tasksHandler.Handle(
            new GetCalendarTasksQuery(
                new DateTime(2026, 11, 1),
                new DateTime(2026, 11, 30)),
            CancellationToken.None);

        Assert.True(novResult.IsSuccess);
        Assert.Equal("Admin", novResult.Value.Meta.Role);
        Assert.Equal("month", novResult.Value.Meta.DefaultView);
        Assert.Equal("all", novResult.Value.Meta.DefaultScope);

        var singleScheduled = Assert.Single(novResult.Value.Items);
        Assert.Equal(crossMonthTask.Id, singleScheduled.Id);
        Assert.Equal("middle", singleScheduled.SpanType);

        var unscheduledHandler = new GetCalendarUnscheduledTasksQueryHandler(repo, currentUser.Object);
        var unscheduledResult = await unscheduledHandler.Handle(
            new GetCalendarUnscheduledTasksQuery(),
            CancellationToken.None);

        Assert.True(unscheduledResult.IsSuccess);
        var singleUnscheduled = Assert.Single(unscheduledResult.Value.Items);
        Assert.Equal(undatedTask.Id, singleUnscheduled.Id);
    }

    [Fact]
    public async Task EmployeeScopeMine_MatchesBothUserIdAndEmployeeProfileId_AndSeparatesCreatedByMe()
    {
        var employeeUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(employeeUserId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);

        var profile = EmployeeProfile.Create(
            employeeUserId,
            "EMP001",
            "Nguyễn Văn Nhân Viên",
            "emp@etm.local",
            Guid.NewGuid(),
            Guid.NewGuid()).Value!;
        db.EmployeeProfiles.Add(profile);

        var project = CreateProject("PRJ1", "Dự án Nội bộ", otherUserId, ProjectStatus.Active);
        var member = ProjectMember.Create(project.Id, employeeUserId, ProjectMemberRole.Developer).Value!;
        db.Projects.Add(project);
        db.ProjectMembers.Add(member);

        // 1. Task giao bằng Users.Id
        var taskByUserId = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc giao theo UserId", "", TaskType.Task, TaskPriority.High, otherUserId,
            new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 6, 0, 0, 0, DateTimeKind.Utc)).Value!;
        db.TaskAssignments.Add(TaskAssignment.Create(taskByUserId.Id, employeeUserId, otherUserId).Value!);

        // 2. Task giao bằng EmployeeProfile.Id
        var taskByProfileId = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc giao theo EmployeeProfileId", "", TaskType.Task, TaskPriority.Medium, otherUserId,
            new DateTime(2026, 11, 7, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 8, 0, 0, 0, DateTimeKind.Utc)).Value!;
        db.TaskAssignments.Add(TaskAssignment.Create(taskByProfileId.Id, profile.Id, otherUserId).Value!);

        // 3. Task chỉ do tôi tạo (ReporterId), giao cho đồng nghiệp khác -> mặc định KHÔNG bao gồm trong scope=mine
        var taskCreatedOnly = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc tôi tạo giao người khác", "", TaskType.Task, TaskPriority.Low, employeeUserId,
            new DateTime(2026, 11, 9, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc)).Value!;
        db.TaskAssignments.Add(TaskAssignment.Create(taskCreatedOnly.Id, otherUserId, employeeUserId).Value!);

        db.TaskItems.AddRange(taskByUserId, taskByProfileId, taskCreatedOnly);
        await db.SaveChangesAsync();

        var accessService = new ProjectAccessService(db, currentUser.Object);
        var repo = new CalendarRepository(db, accessService);
        var handler = new GetCalendarTasksQueryHandler(repo, currentUser.Object);

        // Mặc định Employee (scope = mine, includeCreatedByMe = false): chỉ lấy 2 việc được giao
        var defaultMine = await handler.Handle(
            new GetCalendarTasksQuery(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30)),
            CancellationToken.None);

        Assert.True(defaultMine.IsSuccess);
        Assert.Equal("Employee", defaultMine.Value.Meta.Role);
        Assert.Equal("week", defaultMine.Value.Meta.DefaultView);
        Assert.Equal("mine", defaultMine.Value.Meta.DefaultScope);
        Assert.False(defaultMine.Value.Meta.CanFilterByMember);
        Assert.Equal(2, defaultMine.Value.Items.Count);
        Assert.Contains(defaultMine.Value.Items, x => x.Id == taskByUserId.Id);
        Assert.Contains(defaultMine.Value.Items, x => x.Id == taskByProfileId.Id);
        Assert.DoesNotContain(defaultMine.Value.Items, x => x.Id == taskCreatedOnly.Id);

        // Khi bật includeCreatedByMe = true: lấy cả việc tôi tạo
        var withCreated = await handler.Handle(
            new GetCalendarTasksQuery(
                new DateTime(2026, 11, 1),
                new DateTime(2026, 11, 30),
                Scope: "mine",
                IncludeCreatedByMe: true),
            CancellationToken.None);

        Assert.True(withCreated.IsSuccess);
        Assert.Equal(3, withCreated.Value.Items.Count);

        var dtoByUserId = Assert.Single(withCreated.Value.Items, x => x.Id == taskByUserId.Id);
        Assert.True(dtoByUserId.IsAssignedToMe);
        Assert.False(dtoByUserId.IsCreatedByMe);

        var dtoByProfileId = Assert.Single(withCreated.Value.Items, x => x.Id == taskByProfileId.Id);
        Assert.True(dtoByProfileId.IsAssignedToMe);
        Assert.False(dtoByProfileId.IsCreatedByMe);

        var dtoCreatedOnly = Assert.Single(withCreated.Value.Items, x => x.Id == taskCreatedOnly.Id);
        Assert.False(dtoCreatedOnly.IsAssignedToMe);
        Assert.True(dtoCreatedOnly.IsCreatedByMe);
        Assert.True(dtoCreatedOnly.IsDelegatedByMe);
    }

    [Fact]
    public async Task Employee_PassingOtherAssigneeId_OrCallingWorkload_Returns403Forbidden()
    {
        var employeeUserId = Guid.NewGuid();
        var colleagueId = Guid.NewGuid();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(employeeUserId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);
        var accessService = new ProjectAccessService(db, currentUser.Object);
        var repo = new CalendarRepository(db, accessService);

        // 1. Employee truyền assigneeId của người khác -> 403 Forbidden
        var tasksHandler = new GetCalendarTasksQueryHandler(repo, currentUser.Object);
        var foreignAssigneeResult = await tasksHandler.Handle(
            new GetCalendarTasksQuery(
                new DateTime(2026, 11, 1),
                new DateTime(2026, 11, 30),
                Scope: "project",
                AssigneeId: colleagueId),
            CancellationToken.None);

        Assert.True(foreignAssigneeResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, foreignAssigneeResult.Error.Type);

        // 2. Employee truyền scope=all -> 403 Forbidden
        var scopeAllResult = await tasksHandler.Handle(
            new GetCalendarTasksQuery(
                new DateTime(2026, 11, 1),
                new DateTime(2026, 11, 30),
                Scope: "all"),
            CancellationToken.None);

        Assert.True(scopeAllResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, scopeAllResult.Error.Type);

        // 3. Employee gọi /workload -> 403 Forbidden
        var workloadHandler = new GetCalendarWorkloadQueryHandler(repo, currentUser.Object);
        var workloadResult = await workloadHandler.Handle(
            new GetCalendarWorkloadQuery(new DateTime(2026, 11, 1), new DateTime(2026, 11, 7)),
            CancellationToken.None);

        Assert.True(workloadResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, workloadResult.Error.Type);
    }

    [Fact]
    public async Task EmployeeScopeProject_NeverLeaksOutsideProjectAccessScope_AndSetsReadOnlyOnColleagueTasks()
    {
        var employeeUserId = Guid.NewGuid();
        var colleagueId = Guid.NewGuid();
        var outsiderManagerId = Guid.NewGuid();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(employeeUserId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);

        // Dự án A: Employee là thành viên
        var joinedProject = CreateProject("JOIN", "Dự án Tham Gia", outsiderManagerId, ProjectStatus.Active);
        db.Projects.Add(joinedProject);
        db.ProjectMembers.Add(ProjectMember.Create(joinedProject.Id, employeeUserId, ProjectMemberRole.Developer).Value!);

        // Dự án B: Employee KHÔNG tham gia -> tuyệt đối không được lộ dữ liệu
        var secretProject = CreateProject("SEC", "Dự án Bí Mật Phòng Khác", outsiderManagerId, ProjectStatus.Active);
        db.Projects.Add(secretProject);

        var colleagueTaskInJoined = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc đồng nghiệp trong dự án chung", "", TaskType.Task, TaskPriority.Medium, colleagueId,
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc)).Value!;

        var myReportedTaskInJoined = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc tôi tạo trong dự án chung", "", TaskType.Task, TaskPriority.High, employeeUserId,
            new DateTime(2026, 11, 11, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 13, 0, 0, 0, DateTimeKind.Utc)).Value!;

        var secretTaskOutside = TaskItem.Create(
            secretProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc dự án ngoài phạm vi", "", TaskType.Task, TaskPriority.High, outsiderManagerId,
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc)).Value!;

        db.TaskItems.AddRange(colleagueTaskInJoined, myReportedTaskInJoined, secretTaskOutside);
        await db.SaveChangesAsync();

        var accessService = new ProjectAccessService(db, currentUser.Object);
        var repo = new CalendarRepository(db, accessService);
        var tasksHandler = new GetCalendarTasksQueryHandler(repo, currentUser.Object);

        var projectScopeResult = await tasksHandler.Handle(
            new GetCalendarTasksQuery(
                new DateTime(2026, 11, 1),
                new DateTime(2026, 11, 30),
                Scope: "project"),
            CancellationToken.None);

        Assert.True(projectScopeResult.IsSuccess);
        Assert.Equal(2, projectScopeResult.Value.Items.Count);
        Assert.DoesNotContain(projectScopeResult.Value.Items, x => x.Id == secretTaskOutside.Id);

        var colleagueDto = Assert.Single(projectScopeResult.Value.Items, x => x.Id == colleagueTaskInJoined.Id);
        Assert.False(colleagueDto.CanEdit); // Việc đồng nghiệp xem chỉ đọc
        Assert.False(colleagueDto.CanRemind); // Thành viên thường không có quyền nhắc việc
        Assert.False(colleagueDto.IsAssignedToMe);
        Assert.False(colleagueDto.IsCreatedByMe);

        var myReportedDto = Assert.Single(projectScopeResult.Value.Items, x => x.Id == myReportedTaskInJoined.Id);
        Assert.True(myReportedDto.CanEdit); // Việc do tôi tạo (Reporter) có quyền sửa lịch
        Assert.False(myReportedDto.CanRemind); // Dù là Reporter nhưng không phải PM/Admin thì vẫn không có nút nhắc việc
        Assert.False(myReportedDto.IsAssignedToMe);
        Assert.True(myReportedDto.IsCreatedByMe);
        Assert.False(myReportedDto.IsDelegatedByMe); // Chưa gán người nhận nào nên chưa tính là đã giao cho người khác

        // Kiểm tra thêm Summary endpoint cho Admin vs Employee
        var summaryHandler = new GetCalendarSummaryQueryHandler(repo, currentUser.Object);
        var empSummary = await summaryHandler.Handle(new GetCalendarSummaryQuery(Scope: "project"), CancellationToken.None);
        Assert.True(empSummary.IsSuccess);
        Assert.Null(empSummary.Value.Unassigned); // Employee không nhận trường unassigned của Admin
    }

    [Fact]
    public async Task RemindCalendarTask_SendsRealtimeNotificationToProjectMembers_AndBlocksOutsiderOrDoneTask()
    {
        var pmUserId = Guid.NewGuid();
        var member1UserId = Guid.NewGuid();
        var member2UserId = Guid.NewGuid();
        var outsiderUserId = Guid.NewGuid();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(pmUserId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);

        db.EmployeeProfiles.AddRange(
            EmployeeProfile.Create(pmUserId, "PM01", "Trưởng Dự Án", "pm@etm.local", Guid.NewGuid(), Guid.NewGuid()).Value!,
            EmployeeProfile.Create(member1UserId, "M01", "Thành Viên 1", "m1@etm.local", Guid.NewGuid(), Guid.NewGuid()).Value!,
            EmployeeProfile.Create(member2UserId, "M02", "Thành Viên 2", "m2@etm.local", Guid.NewGuid(), Guid.NewGuid()).Value!);

        var project = CreateProject("REM", "Dự án Nhắc Việc", pmUserId, ProjectStatus.Active);
        project.EnsureManagerMember(pmUserId);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(
            ProjectMember.Create(project.Id, member1UserId, ProjectMemberRole.Developer).Value!,
            ProjectMember.Create(project.Id, member2UserId, ProjectMemberRole.Tester).Value!);

        var todayUtc = DateTime.UtcNow.Date;
        var activeTask = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Hoàn thiện báo cáo nghiệm thu", "Cần nộp đúng hạn",
            TaskType.Task, TaskPriority.High, pmUserId,
            todayUtc,
            todayUtc.AddDays(5)).Value!;

        var doneTask = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc đã hoàn thành", "",
            TaskType.Task, TaskPriority.Low, pmUserId,
            new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc)).Value!;
        doneTask.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.Done);

        db.TaskItems.AddRange(activeTask, doneTask);
        await db.SaveChangesAsync();

        var accessService = new ProjectAccessService(db, currentUser.Object);
        var taskRepo = new Mock<ITaskItemRepository>();
        taskRepo.Setup(r => r.GetByIdAsync(activeTask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(activeTask);
        taskRepo.Setup(r => r.GetByIdAsync(doneTask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doneTask);

        var projRepo = new Mock<IProjectRepository>();
        projRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);

        var empRepo = new Mock<IEmployeeProfileRepository>();
        var projectRecipients = new ProjectNotificationRecipientResolver(db);
        var taskRecipients = new TaskNotificationRecipientResolver(db);
        var calRepo = new CalendarRepository(db, accessService);

        List<Guid>? sentRecipientIds = null;
        string? sentCode = null;
        string? sentTitle = null;
        string? sentContent = null;
        var notificationMock = new Mock<INotificationService>();
        notificationMock
            .Setup(n => n.SendToUsersAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                NotificationType.Task,
                NotificationPriority.High,
                pmUserId,
                It.IsAny<IEnumerable<Guid>>(),
                activeTask.Id,
                null,
                null,
                project.Id,
                activeTask.BoardId,
                "TASK_REMINDER",
                null,
                true,
                It.IsAny<CancellationToken>()))
            .Callback<string, string, NotificationType, NotificationPriority, Guid, IEnumerable<Guid>, Guid?, Guid?, Guid?, Guid?, Guid?, string?, string?, bool, CancellationToken>(
                (title, content, _, _, _, recipients, _, _, _, _, _, code, _, _, _) =>
                {
                    sentTitle = title;
                    sentContent = content;
                    sentRecipientIds = recipients.ToList();
                    sentCode = code;
                })
            .Returns(Task.CompletedTask);

        var handler = new RemindCalendarTaskCommandHandler(
            taskRepo.Object,
            projRepo.Object,
            accessService,
            projectRecipients,
            taskRecipients,
            calRepo,
            empRepo.Object,
            notificationMock.Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object);

        // 1. PM dự án gửi nhắc việc tới toàn bộ thành viên dự án thành công, nội dung có tên task cần làm + số ngày còn đến hạn (5 ngày)
        var okResult = await handler.Handle(
            new RemindCalendarTaskCommand(activeTask.Id, "project", "Anh em hoàn tất trước 17h nhé!"),
            CancellationToken.None);

        Assert.True(okResult.IsSuccess);
        Assert.Equal(2, okResult.Value.RecipientCount);
        Assert.Equal(5, okResult.Value.DaysRemaining);
        Assert.Equal("TASK_REMINDER", sentCode);
        Assert.Contains("Còn 5 ngày đến hạn", sentTitle);
        Assert.Contains("Hoàn thiện báo cáo nghiệm thu", sentContent);
        Assert.Contains("còn 5 ngày đến hạn", sentContent);
        Assert.NotNull(sentRecipientIds);
        Assert.Contains(member1UserId, sentRecipientIds!);
        Assert.Contains(member2UserId, sentRecipientIds!);
        Assert.DoesNotContain(pmUserId, sentRecipientIds!);

        // 2. Thành viên thường trong dự án (member1UserId, KHÔNG phải PM/Admin) bấm nhắc việc -> bị chặn 403 Forbidden
        var regularMemberUser = new Mock<ICurrentUser>();
        regularMemberUser.SetupGet(u => u.UserId).Returns(member1UserId);
        regularMemberUser.SetupGet(u => u.IsAdmin).Returns(false);
        var regularMemberAccess = new ProjectAccessService(db, regularMemberUser.Object);

        var regularMemberHandler = new RemindCalendarTaskCommandHandler(
            taskRepo.Object,
            projRepo.Object,
            regularMemberAccess,
            projectRecipients,
            taskRecipients,
            new CalendarRepository(db, regularMemberAccess),
            empRepo.Object,
            notificationMock.Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            regularMemberUser.Object);

        var memberRemindResult = await regularMemberHandler.Handle(
            new RemindCalendarTaskCommand(activeTask.Id, "project", null),
            CancellationToken.None);
        Assert.True(memberRemindResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, memberRemindResult.Error.Type);
        Assert.Equal("Calendar.ForbiddenRemindRole", memberRemindResult.Error.Code);

        // 2. Task đã Done -> từ chối nhắc nhở
        var doneResult = await handler.Handle(
            new RemindCalendarTaskCommand(doneTask.Id, "project", null),
            CancellationToken.None);
        Assert.True(doneResult.IsFailure);
        Assert.Equal("Calendar.TaskAlreadyDone", doneResult.Error.Code);

        // 3. Người ngoài dự án gọi nhắc việc -> bị chặn 403 Forbidden
        var outsiderUser = new Mock<ICurrentUser>();
        outsiderUser.SetupGet(u => u.UserId).Returns(outsiderUserId);
        outsiderUser.SetupGet(u => u.IsAdmin).Returns(false);
        var outsiderAccess = new ProjectAccessService(db, outsiderUser.Object);

        var outsiderHandler = new RemindCalendarTaskCommandHandler(
            taskRepo.Object,
            projRepo.Object,
            outsiderAccess,
            projectRecipients,
            taskRecipients,
            new CalendarRepository(db, outsiderAccess),
            empRepo.Object,
            notificationMock.Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            outsiderUser.Object);

        var forbiddenResult = await outsiderHandler.Handle(
            new RemindCalendarTaskCommand(activeTask.Id, "project", "Thử gửi trái phép"),
            CancellationToken.None);
        Assert.True(forbiddenResult.IsFailure);
        Assert.Equal(ErrorType.Forbidden, forbiddenResult.Error.Type);
    }

    [Fact]
    public async Task GetCalendarAiSummary_Returns100PercentExactDatabaseCounts_ForTodoInProgressReviewDoneAndUnscheduled()
    {
        var adminId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(adminId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(true);

        await using var db = CreateInMemoryDb(currentUser.Object);
        var project = CreateProject("AISUM", "Dự án Chuẩn Dữ Liệu AI", adminId, ProjectStatus.Active);
        db.Projects.Add(project);

        var tTodo = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Việc Cần Làm 1", "", TaskType.Task, TaskPriority.High, adminId,
            new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc)).Value!;

        var tInProg = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Việc Đang Làm 1", "", TaskType.Task, TaskPriority.Medium, adminId,
            new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc)).Value!;
        tInProg.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.InProgress);

        var tReview = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Việc Chờ Duyệt 1", "", TaskType.Task, TaskPriority.High, adminId,
            new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc)).Value!;
        tReview.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.Review);

        var tDone = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Việc Đã Xong 1", "", TaskType.Task, TaskPriority.Low, adminId,
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 3, 0, 0, 0, DateTimeKind.Utc)).Value!;
        tDone.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.Done);

        var tUnscheduled = TaskItem.Create(project.Id, Guid.NewGuid(), Guid.NewGuid(), "Việc Chưa Xếp Ngày", "", TaskType.Task, TaskPriority.Medium, adminId,
            null, null).Value!;

        db.TaskItems.AddRange(tTodo, tInProg, tReview, tDone, tUnscheduled);
        await db.SaveChangesAsync();

        var accessService = new ProjectAccessService(db, currentUser.Object);
        var repo = new CalendarRepository(db, accessService);

        var geminiMock = new Mock<IGeminiChatService>();
        geminiMock
            .Setup(g => g.GenerateAnswerAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<List<GeminiMessage>>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("Tổng quan tiến độ chính xác.\n- Ưu tiên xử lý việc quá hạn.\n- Nghiệm thu việc chờ duyệt.");

        var aiHandler = new GetCalendarAiSummaryQueryHandler(
            repo,
            currentUser.Object,
            geminiMock.Object,
            new Mock<ILogger<GetCalendarAiSummaryQueryHandler>>().Object);

        var result = await aiHandler.Handle(
            new GetCalendarAiSummaryQuery(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30)),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.Value.TotalScheduledTasks);
        Assert.Equal(1, result.Value.TodoCount);
        Assert.Equal(1, result.Value.InProgressCount);
        Assert.Equal(1, result.Value.ReviewCount);
        Assert.Equal(1, result.Value.DoneCount);
        Assert.Equal(1, result.Value.UnscheduledCount);
        Assert.Equal(25.0, result.Value.CompletionRatePercent);
        Assert.Equal(3, result.Value.NeedActionTasks.Count);
        Assert.Single(result.Value.CompletedTasks);
        Assert.Equal(tDone.Id, result.Value.CompletedTasks[0].Id);
    }

    [Fact]
    public async Task OverdueOnlyAndUnscheduled_MatchSummaryCounts_IgnoreStatusPriorityUnassignedFilters_AndEnforceEmployeeScope()
    {
        var employeeUserId = Guid.NewGuid();
        var otherManagerId = Guid.NewGuid();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(u => u.UserId).Returns(employeeUserId);
        currentUser.SetupGet(u => u.IsAdmin).Returns(false);

        await using var db = CreateInMemoryDb(currentUser.Object);

        var joinedProject = CreateProject("JOIN2", "Dự án Nhân Viên Tham Gia", otherManagerId, ProjectStatus.Active);
        var outsiderProject = CreateProject("OUT2", "Dự án Ngoài Phạm Vi", otherManagerId, ProjectStatus.Active);
        db.Projects.AddRange(joinedProject, outsiderProject);
        db.ProjectMembers.Add(ProjectMember.Create(joinedProject.Id, employeeUserId, ProjectMemberRole.Developer).Value!);

        var todayUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);

        // 2 việc mở quá hạn trong dự án tham gia (1 việc từ 2 tháng trước nằm ngoài kỳ đang hỏi, 1 việc tuần trước)
        var overdueTwoMonthsAgo = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc quá hạn 2 tháng trước", "", TaskType.Task, TaskPriority.High, otherManagerId,
            todayUtc.AddDays(-65), todayUtc.AddDays(-60)).Value!;
        db.TaskAssignments.Add(TaskAssignment.Create(overdueTwoMonthsAgo.Id, employeeUserId, otherManagerId).Value!);

        var overdueLastWeek = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc quá hạn tuần trước", "", TaskType.Task, TaskPriority.Medium, otherManagerId,
            todayUtc.AddDays(-10), todayUtc.AddDays(-3)).Value!;
        overdueLastWeek.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.InProgress);
        db.TaskAssignments.Add(TaskAssignment.Create(overdueLastWeek.Id, employeeUserId, otherManagerId).Value!);

        // 1 việc hạn cũ nhưng đã Done -> không tính vào quá hạn
        var overdueButDone = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc hạn cũ đã hoàn thành", "", TaskType.Task, TaskPriority.High, otherManagerId,
            todayUtc.AddDays(-20), todayUtc.AddDays(-15)).Value!;
        overdueButDone.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.Done);
        db.TaskAssignments.Add(TaskAssignment.Create(overdueButDone.Id, employeeUserId, otherManagerId).Value!);

        // 1 việc chưa đến hạn trong tuần hiện tại -> không tính vào quá hạn
        var upcomingInWindow = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc sắp tới trong tuần", "", TaskType.Task, TaskPriority.Medium, otherManagerId,
            todayUtc.AddDays(1), todayUtc.AddDays(3)).Value!;
        db.TaskAssignments.Add(TaskAssignment.Create(upcomingInWindow.Id, employeeUserId, otherManagerId).Value!);

        // 2 việc chưa xếp lịch đang mở + 1 việc chưa xếp lịch đã Done
        var unscheduledTodo = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc chưa xếp lịch Todo", "", TaskType.Task, TaskPriority.High, otherManagerId,
            null, null).Value!;
        db.TaskAssignments.Add(TaskAssignment.Create(unscheduledTodo.Id, employeeUserId, otherManagerId).Value!);

        var unscheduledInProgress = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc chưa xếp lịch InProgress", "", TaskType.Task, TaskPriority.Medium, otherManagerId,
            null, null).Value!;
        unscheduledInProgress.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.InProgress);

        var unscheduledDone = TaskItem.Create(
            joinedProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc chưa xếp lịch nhưng đã Done", "", TaskType.Task, TaskPriority.Low, otherManagerId,
            null, null).Value!;
        unscheduledDone.ChangeStatus(Domain.Enums.TaskManagementEnum.TaskStatus.Done);

        // Việc quá hạn & chưa xếp lịch thuộc dự án nhân viên KHÔNG tham gia -> tuyệt đối không lộ
        var outsiderOverdue = TaskItem.Create(
            outsiderProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc quá hạn dự án khác", "", TaskType.Task, TaskPriority.High, otherManagerId,
            todayUtc.AddDays(-8), todayUtc.AddDays(-4)).Value!;

        var outsiderUnscheduled = TaskItem.Create(
            outsiderProject.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Việc chưa xếp lịch dự án khác", "", TaskType.Task, TaskPriority.High, otherManagerId,
            null, null).Value!;

        db.TaskItems.AddRange(
            overdueTwoMonthsAgo,
            overdueLastWeek,
            overdueButDone,
            upcomingInWindow,
            unscheduledTodo,
            unscheduledInProgress,
            unscheduledDone,
            outsiderOverdue,
            outsiderUnscheduled);
        await db.SaveChangesAsync();

        var accessService = new ProjectAccessService(db, currentUser.Object);
        var repo = new CalendarRepository(db, accessService);

        var summaryHandler = new GetCalendarSummaryQueryHandler(repo, currentUser.Object);
        var tasksHandler = new GetCalendarTasksQueryHandler(repo, currentUser.Object);
        var unscheduledHandler = new GetCalendarUnscheduledTasksQueryHandler(repo, currentUser.Object);

        var summaryRes = await summaryHandler.Handle(
            new GetCalendarSummaryQuery(Scope: "project"),
            CancellationToken.None);
        Assert.True(summaryRes.IsSuccess);
        Assert.Equal(2, summaryRes.Value.Overdue);
        Assert.Equal(2, summaryRes.Value.Unscheduled);

        // (a) & (c): Hỏi tuần hiện tại [todayUtc, todayUtc + 6] kèm Status/Priority/UnassignedOnly xung đột nhưng bật OverdueOnly = true
        var overdueRes = await tasksHandler.Handle(
            new GetCalendarTasksQuery(
                StartDate: todayUtc,
                EndDate: todayUtc.AddDays(6),
                Scope: "project",
                Status: Domain.Enums.TaskManagementEnum.TaskStatus.Review,
                Priority: TaskPriority.Low,
                UnassignedOnly: true,
                OverdueOnly: true),
            CancellationToken.None);

        Assert.True(overdueRes.IsSuccess);
        Assert.Equal(summaryRes.Value.Overdue, overdueRes.Value.Items.Count);
        Assert.Contains(overdueRes.Value.Items, x => x.Id == overdueTwoMonthsAgo.Id);
        Assert.Contains(overdueRes.Value.Items, x => x.Id == overdueLastWeek.Id);
        Assert.DoesNotContain(overdueRes.Value.Items, x => x.Id == overdueButDone.Id);
        Assert.DoesNotContain(overdueRes.Value.Items, x => x.Id == upcomingInWindow.Id);
        Assert.DoesNotContain(overdueRes.Value.Items, x => x.Id == outsiderOverdue.Id);

        // (b) & (c): Gọi /unscheduled kèm Status/Priority/UnassignedOnly xung đột -> vẫn trả đúng 2 việc mở, khớp summary.Unscheduled
        var unscheduledRes = await unscheduledHandler.Handle(
            new GetCalendarUnscheduledTasksQuery(
                Scope: "project",
                Status: Domain.Enums.TaskManagementEnum.TaskStatus.Review,
                Priority: TaskPriority.Low,
                UnassignedOnly: true),
            CancellationToken.None);

        Assert.True(unscheduledRes.IsSuccess);
        Assert.Equal(summaryRes.Value.Unscheduled, unscheduledRes.Value.Items.Count);
        Assert.Contains(unscheduledRes.Value.Items, x => x.Id == unscheduledTodo.Id);
        Assert.Contains(unscheduledRes.Value.Items, x => x.Id == unscheduledInProgress.Id);
        Assert.DoesNotContain(unscheduledRes.Value.Items, x => x.Id == unscheduledDone.Id);
        Assert.DoesNotContain(unscheduledRes.Value.Items, x => x.Id == outsiderUnscheduled.Id);
    }
}
