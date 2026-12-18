using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Http;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Handle.Department.command.Create;
using EnterpriseTaskManagement.Application.Handle.Department.command.Update;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetAllDepartment;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetByIdDepartment;
using EnterpriseTaskManagement.Application.Handle.Department.Queries.GetDepartmentMembers;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetPagedEmployees;
using EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;
using EnterpriseTaskManagement.Application.Handle.Position.Command.UpdatePosition;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetAllPosition;
using EnterpriseTaskManagement.Application.Handle.Position.Queries.GetPagedPositions;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;
using EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;
using EnterpriseTaskManagement.Application.Handle.Project.Command.UpdateProject;
using EnterpriseTaskManagement.Application.Handle.RecycleBin.Queries.GetPagedRecycleBin;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;
using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums;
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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class DepartmentAndProjectManagerFlowTests
{
    [Fact]
    public async Task CreateDepartment_WithManagerUserId_SetsManagerAndCreatesHeadMember()
    {
        var managerUserId = Guid.NewGuid();
        var posId = Guid.NewGuid();
        var dummyDeptId = Guid.NewGuid();

        var profile = EmployeeProfile.Create(
            managerUserId,
            "EMP001",
            "Nguyễn Quản Lý",
            "manager@company.vn",
            dummyDeptId,
            posId).Value!;

        Department? savedDept = null;
        DepartmentMember? addedMember = null;

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.ExistsByCodeAsync("DEP01", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        deptRepo.Setup(r => r.ExistsByNameAsync("Phòng Phát Triển", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        deptRepo.Setup(r => r.AddAsync(It.IsAny<Department>(), It.IsAny<CancellationToken>()))
            .Callback<Department, CancellationToken>((d, _) => savedDept = d)
            .Returns(Task.CompletedTask);

        var memberRepo = new Mock<IDepartmentMemberRepository>();
        memberRepo.Setup(r => r.GetMembersByDepartmentIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DepartmentMember>());
        memberRepo.Setup(r => r.AddAsync(It.IsAny<DepartmentMember>(), It.IsAny<CancellationToken>()))
            .Callback<DepartmentMember, CancellationToken>((m, _) => addedMember = m)
            .Returns(Task.CompletedTask);

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetByUserIdAsync(managerUserId, It.IsAny<CancellationToken>())).ReturnsAsync(profile);

        var handler = new CreateDepartmentCommandHandler(
            new Mock<IUnitOfWork>().Object,
            deptRepo.Object,
            new Mock<IAuditTrail>().Object,
            new Mock<ICurrentUser>().Object,
            new Mock<ICurrentRequestContext>().Object,
            memberRepo.Object,
            empRepo.Object,
            new Mock<IUserRepository>().Object);

        var result = await handler.Handle(
            new CreateDepartmentCommand("DEP01", "Phòng Phát Triển", "Phòng R&D", true, managerUserId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(savedDept);
        Assert.Equal(managerUserId, savedDept!.ManagerUserId);
        Assert.Equal("Nguyễn Quản Lý", result.Value!.ManagerName);

        Assert.NotNull(addedMember);
        Assert.Equal(managerUserId, addedMember!.UserId);
        Assert.Equal(DepartmentMemberRole.Head, addedMember.Role);
        Assert.True(addedMember.IsActive);
    }

    [Fact]
    public async Task UpdateDepartment_ChangingManager_PromotesNewHeadAndDemotesPreviousHead()
    {
        var oldManagerId = Guid.NewGuid();
        var newManagerId = Guid.NewGuid();
        var dept = Department.Create("DEP02", "Phòng QA", "Kiểm thử", true).Value!;
        dept.SetManager(oldManagerId);

        var oldHeadMember = DepartmentMember.Create(dept.Id, oldManagerId, DepartmentMemberRole.Head).Value!;
        var newProfile = EmployeeProfile.Create(
            newManagerId,
            "EMP009",
            "Trần Trưởng Phòng Mới",
            "newhead@company.vn",
            dept.Id,
            Guid.NewGuid()).Value!;

        DepartmentMember? addedNewHead = null;

        var accessService = new Mock<IDepartmentAccessService>();
        accessService.Setup(s => s.CanManageDepartmentAsync(dept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.GetByIdAsync(dept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dept);

        var memberRepo = new Mock<IDepartmentMemberRepository>();
        memberRepo.Setup(r => r.GetMembersByDepartmentIdAsync(dept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DepartmentMember> { oldHeadMember });
        memberRepo.Setup(r => r.AddAsync(It.IsAny<DepartmentMember>(), It.IsAny<CancellationToken>()))
            .Callback<DepartmentMember, CancellationToken>((m, _) => addedNewHead = m)
            .Returns(Task.CompletedTask);

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetByUserIdAsync(newManagerId, It.IsAny<CancellationToken>())).ReturnsAsync(newProfile);

        var handler = new UpdateDepartmentCommandHandler(
            new Mock<IUnitOfWork>().Object,
            new Mock<IAuditTrail>().Object,
            deptRepo.Object,
            accessService.Object,
            memberRepo.Object,
            empRepo.Object,
            new Mock<IUserRepository>().Object);

        var cmd = new UpdateDepartmentCommand(
            dept.Id,
            "DEP02",
            "Phòng QA",
            true,
            "Kiểm thử phần mềm",
            ManagerUserId: newManagerId);

        var result = await handler.Handle(cmd, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(newManagerId, dept.ManagerUserId);
        Assert.Equal(DepartmentMemberRole.Member, oldHeadMember.Role);
        Assert.NotNull(addedNewHead);
        Assert.Equal(newManagerId, addedNewHead!.UserId);
        Assert.Equal(DepartmentMemberRole.Head, addedNewHead.Role);
    }

    [Fact]
    public async Task CreateProject_EnforcesBothProjectManagerAndDepartmentHeadAsMandatoryMembers()
    {
        var deptHeadId = Guid.NewGuid();
        var projectPmId = Guid.NewGuid();
        var extraDevId = Guid.NewGuid();
        var creatorId = Guid.NewGuid();

        var dept = Department.Create("IT", "Công nghệ thông tin", "Phòng IT", true).Value!;
        dept.SetManager(deptHeadId);

        Project? savedProject = null;
        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.ExistsByCodeAsync("PRJ777", It.IsAny<CancellationToken>())).ReturnsAsync(false);
        projectRepo.Setup(r => r.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()))
            .Callback<Project, CancellationToken>((p, _) => savedProject = p)
            .Returns(Task.CompletedTask);
        projectRepo.Setup(r => r.GetDetailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProjectDetail { Id = Guid.NewGuid(), Code = "PRJ777", Name = "Core ERP" });

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.GetByIdAsync(dept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dept);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(creatorId);
        var publisher = new Mock<IPublisher>();

        var handler = new CreateProjectCommandHandler(
            projectRepo.Object,
            deptRepo.Object,
            new Mock<IKanbanBoardRepository>().Object,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            new Mock<IUnitOfWork>().Object,
            currentUser.Object,
            publisher.Object);

        // Request chỉ truyền extraDevId, KHÔNG truyền projectPmId và deptHeadId trong MemberIds
        var cmd = new CreateProjectCommand(
            "PRJ777",
            "Core ERP",
            "Hệ thống ERP",
            dept.Id,
            projectPmId,
            new[] { extraDevId },
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(45),
            ProjectPriority.High);

        var result = await handler.Handle(cmd, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(savedProject);
        Assert.Equal(3, savedProject!.Members.Count(m => m.IsActive));
        Assert.Contains(savedProject.Members, m => m.EmployeeId == projectPmId && m.Role == ProjectMemberRole.ProjectManager && m.IsActive);
        Assert.Contains(savedProject.Members, m => m.EmployeeId == deptHeadId && m.IsActive);
        Assert.Contains(savedProject.Members, m => m.EmployeeId == extraDevId && m.IsActive);

        publisher.Verify(p => p.Publish(It.IsAny<ProjectMemberAddedEvent>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task PagedQueries_Employees_Positions_RecycleBin_ReturnExpectedSlicesAndTotals()
    {
        // 1. Paged Employees
        var allEmployees = Enumerable.Range(1, 25)
            .Select(i => new EmployeeResponseDto
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                EmployeeCode = $"EMP{i:000}",
                FullName = $"Nhân viên {i}",
                Email = $"nv{i}@company.vn",
                Username = $"nv{i}",
                PositionId = Guid.NewGuid(),
                PositionName = "Developer",
                IsActive = true
            })
            .ToList();

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetAllAsync(null, null, null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(allEmployees);

        var empHandler = new GetPagedEmployeesQueryHandler(empRepo.Object, NullLogger<GetPagedEmployeesQueryHandler>.Instance);
        var empPage2 = await empHandler.Handle(new GetPagedEmployeesQuery(PageNumber: 2, PageSize: 10), CancellationToken.None);

        Assert.True(empPage2.IsSuccess);
        Assert.Equal(25, empPage2.Value!.TotalCount);
        Assert.Equal(3, empPage2.Value.TotalPages);
        Assert.Equal(10, empPage2.Value.Items.Count);
        Assert.Equal("EMP011", empPage2.Value.Items[0].EmployeeCode);

        // 2. Paged Positions
        var positions = Enumerable.Range(1, 15)
            .Select(i => Position.Create($"POS_{i:00}", $"Chức vụ {i:00}", "Mô tả").Value!)
            .ToList();

        var posRepo = new Mock<IPositionRepository>();
        posRepo.Setup(r => r.GetAllAsync(true, It.IsAny<CancellationToken>())).ReturnsAsync(positions);
        posRepo.Setup(r => r.GetEmployeeCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var posHandler = new GetPagedPositionsQueryHandler(posRepo.Object, NullLogger<GetPagedPositionsQueryHandler>.Instance);
        var posPage2 = await posHandler.Handle(new GetPagedPositionsQuery(PageNumber: 2, PageSize: 10), CancellationToken.None);

        Assert.True(posPage2.IsSuccess);
        Assert.Equal(15, posPage2.Value!.TotalCount);
        Assert.Equal(2, posPage2.Value.TotalPages);
        Assert.Equal(5, posPage2.Value.Items.Count);

        // 3. Paged RecycleBin
        var deletedProjects = Enumerable.Range(1, 12)
            .Select(i => new DeletedProjectDto(Guid.NewGuid(), $"PRJ{i:00}", $"Dự án xóa {i}", DateTime.UtcNow, "Admin"))
            .ToList();
        var deletedTasks = Enumerable.Range(1, 3)
            .Select(i => new DeletedTaskDto(Guid.NewGuid(), $"Task xóa {i}", Guid.NewGuid(), "Dự án A", DateTime.UtcNow, "Admin"))
            .ToList();

        var rbRepo = new Mock<IRecycleBinRepository>();
        var adminId = Guid.NewGuid();
        rbRepo.Setup(r => r.GetDeletedItemsAsync(adminId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecycleBinSummaryDto(deletedProjects, deletedTasks));

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.UserId).Returns(adminId);
        currentUser.Setup(u => u.IsAdmin).Returns(true);

        var rbHandler = new GetPagedRecycleBinQueryHandler(rbRepo.Object, currentUser.Object);
        var rbRes = await rbHandler.Handle(new GetPagedRecycleBinQuery("projects", PageNumber: 2, PageSize: 5), CancellationToken.None);

        Assert.True(rbRes.IsSuccess);
        Assert.Equal(12, rbRes.Value!.TotalDeletedProjects);
        Assert.Equal(3, rbRes.Value.TotalDeletedTasks);
        Assert.NotNull(rbRes.Value.ProjectsPage);
        Assert.Equal(5, rbRes.Value.ProjectsPage!.Items.Count);
        Assert.Equal(3, rbRes.Value.ProjectsPage.TotalPages);
    }

    [Fact]
    public async Task GetAllDepartments_DoesNotResolveManagerFromPositionTitle_WhenManagerUserIdIsNull()
    {
        var dept = Department.Create("IT", "Phòng Công Nghệ", "IT Dept", true).Value!;
        var legacyManagerUserId = Guid.NewGuid();

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Department, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        deptRepo.Setup(r => r.GetPagedAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
                0, 10,
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, object>>>(),
                true,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Department> { dept });

        var memberRepo = new Mock<IDepartmentMemberRepository>();
        memberRepo.Setup(r => r.GetMembersByDepartmentIdAsync(dept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DepartmentMember>());

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetAllAsync(null, null, null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeResponseDto>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    UserId = legacyManagerUserId,
                    EmployeeCode = "EMP005",
                    FullName = "Lê Quản Lý Cũ",
                    Email = "legacy.mgr@company.vn",
                    DepartmentId = dept.Id,
                    DepartmentName = dept.Name,
                    PositionId = Guid.NewGuid(),
                    PositionCode = "MANAGER",
                    PositionName = "Manager",
                    IsActive = true
                }
            });

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(user => user.IsAdmin).Returns(true);

        var handler = new GetAllDepartmentQueriesHandler(
            deptRepo.Object,
            memberRepo.Object,
            empRepo.Object,
            currentUser.Object);
        var res = await handler.Handle(
            new GetAllDepartmentQueries(null, null, null, null, null, null, null, "Name", false, 1, 10),
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Single(res.Value!.Items);
        Assert.Null(res.Value.Items[0].ManagerUserId);
        Assert.Null(res.Value.Items[0].ManagerName);
    }

    [Fact]
    public async Task CreateDepartment_BlocksManagerWhoAlreadyManagesAnotherActiveDepartment()
    {
        var existingManagerUserId = Guid.NewGuid();
        var deptA = Department.Create("DEPA", "Phòng Kinh Doanh", "Sales", true).Value!;
        deptA.SetManager(existingManagerUserId);

        var profile = EmployeeProfile.Create(
            existingManagerUserId,
            "EMP010",
            "Phạm Trưởng Phòng A",
            "head.a@company.vn",
            deptA.Id,
            Guid.NewGuid()).Value!;

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.ExistsByCodeAsync("DEPB", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        deptRepo.Setup(r => r.ExistsByNameAsync("Phòng Marketing", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        deptRepo.Setup(r => r.GetPagedAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
                0, 500,
                It.IsAny<System.Linq.Expressions.Expression<Func<Department, object>>>(),
                true,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Department> { deptA });

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetByUserIdAsync(existingManagerUserId, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        empRepo.Setup(r => r.GetAllAsync(null, null, null, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<EmployeeResponseDto>
            {
                new()
                {
                    Id = profile.Id,
                    UserId = existingManagerUserId,
                    EmployeeCode = "EMP010",
                    FullName = "Phạm Trưởng Phòng A",
                    Email = "head.a@company.vn",
                    DepartmentId = deptA.Id,
                    PositionCode = "MANAGER",
                    PositionName = "Trưởng phòng",
                    IsActive = true
                }
            });

        var handler = new CreateDepartmentCommandHandler(
            new Mock<IUnitOfWork>().Object,
            deptRepo.Object,
            new Mock<IAuditTrail>().Object,
            new Mock<ICurrentUser>().Object,
            new Mock<ICurrentRequestContext>().Object,
            new Mock<IDepartmentMemberRepository>().Object,
            empRepo.Object,
            new Mock<IUserRepository>().Object);

        var res = await handler.Handle(
            new CreateDepartmentCommand("DEPB", "Phòng Marketing", "MKT", true, existingManagerUserId),
            CancellationToken.None);

        Assert.True(res.IsFailure);
        Assert.Equal("Department.ManagerAlreadyAssignedElsewhere", res.Error.Code);
    }

    [Fact]
    public async Task UpdateDepartment_AppointingInternAsManager_AtomicallyUpdatesPositionToManager_AndDemotesOldManagerPosition()
    {
        var oldManagerUserId = Guid.NewGuid();
        var internUserId = Guid.NewGuid();
        var dept = Department.Create("ENG", "Phòng Kỹ Thuật", "Engineering", true).Value!;
        dept.SetManager(oldManagerUserId);

        var managerPos = Position.Create("MANAGER", "Quản lý", "Trưởng phòng").Value!;
        var internPos = Position.Create("INTERN", "Thực tập sinh", "Intern").Value!;
        var staffPos = Position.Create("STAFF", "Nhân viên", "Chuyên viên").Value!;

        var oldMgrProfile = EmployeeProfile.Create(
            oldManagerUserId, "EMP001", "Trưởng Phòng Cũ", "old@company.vn", dept.Id, managerPos.Id).Value!;
        var internProfile = EmployeeProfile.Create(
            internUserId, "EMP099", "Nguyễn Thực Tập", "intern@company.vn", dept.Id, internPos.Id).Value!;

        var oldHeadMember = DepartmentMember.Create(dept.Id, oldManagerUserId, DepartmentMemberRole.Head).Value!;
        var internMember = DepartmentMember.Create(dept.Id, internUserId, DepartmentMemberRole.Member).Value!;

        var accessService = new Mock<IDepartmentAccessService>();
        accessService.Setup(s => s.CanManageDepartmentAsync(dept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var deptRepo = new Mock<IDepartmentRepository>();
        deptRepo.Setup(r => r.GetByIdAsync(dept.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dept);

        var memberRepo = new Mock<IDepartmentMemberRepository>();
        memberRepo.Setup(r => r.GetMembersByDepartmentIdAsync(dept.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DepartmentMember> { oldHeadMember, internMember });
        memberRepo.Setup(r => r.GetMemberAsync(dept.Id, oldManagerUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oldHeadMember);
        memberRepo.Setup(r => r.GetMemberAsync(dept.Id, internUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(internMember);

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetByUserIdAsync(internUserId, It.IsAny<CancellationToken>())).ReturnsAsync(internProfile);
        empRepo.Setup(r => r.GetByUserIdAsync(oldManagerUserId, It.IsAny<CancellationToken>())).ReturnsAsync(oldMgrProfile);
        empRepo.Setup(r => r.GetByIdForUpdateAsync(internProfile.Id, It.IsAny<CancellationToken>())).ReturnsAsync(internProfile);
        empRepo.Setup(r => r.GetByIdForUpdateAsync(oldMgrProfile.Id, It.IsAny<CancellationToken>())).ReturnsAsync(oldMgrProfile);

        var posRepo = new Mock<IPositionRepository>();
        posRepo.Setup(r => r.GetAllAsync(false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Position> { managerPos, internPos, staffPos });

        var handler = new UpdateDepartmentCommandHandler(
            new Mock<IUnitOfWork>().Object,
            new Mock<IAuditTrail>().Object,
            deptRepo.Object,
            accessService.Object,
            memberRepo.Object,
            empRepo.Object,
            new Mock<IUserRepository>().Object,
            posRepo.Object);

        var res = await handler.Handle(
            new UpdateDepartmentCommand(dept.Id, "ENG", "Phòng Kỹ Thuật", true, "Engineering", ManagerUserId: internUserId),
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        // 1. Phòng ban cập nhật Manager mới
        Assert.Equal(internUserId, dept.ManagerUserId);
        // 2. Nhân viên mới đồng bộ DepartmentMember (Head) nhưng KHÔNG tự đổi EmployeeProfile.PositionId
        Assert.Equal(DepartmentMemberRole.Head, internMember.Role);
        Assert.Equal(internPos.Id, internProfile.PositionId);
        // 3. Trưởng phòng cũ tự động hạ DepartmentMember (Member) nhưng giữ nguyên EmployeeProfile.PositionId
        Assert.Equal(DepartmentMemberRole.Member, oldHeadMember.Role);
        Assert.Equal(managerPos.Id, oldMgrProfile.PositionId);
    }

    [Fact]
    public async Task GetPagedEmployees_ForEmployeeRole_StrictlyScopesToOwnDepartmentAndActiveOnly()
    {
        var myDeptId = Guid.NewGuid();
        var otherDeptId = Guid.NewGuid();
        var employeeUserId = Guid.NewGuid();

        var viewerProfile = EmployeeProfile.Create(
            employeeUserId, "EMP101", "Nhân Viên A", "nva@company.vn", myDeptId, Guid.NewGuid()).Value!;

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.IsAdmin).Returns(false);
        currentUser.Setup(u => u.UserId).Returns(employeeUserId);

        Guid? capturedDepartmentId = null;
        bool? capturedIncludeInactive = null;

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(r => r.GetByUserIdAsync(employeeUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(viewerProfile);
        empRepo.Setup(r => r.GetAllAsync(
                It.IsAny<string?>(),
                It.IsAny<Guid?>(),
                It.IsAny<Guid?>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .Callback<string?, Guid?, Guid?, bool, CancellationToken>((_, dId, _, inc, _) =>
            {
                capturedDepartmentId = dId;
                capturedIncludeInactive = inc;
            })
            .ReturnsAsync(new List<EmployeeResponseDto>
            {
                new()
                {
                    Id = viewerProfile.Id,
                    UserId = employeeUserId,
                    EmployeeCode = "EMP101",
                    FullName = "Nhân Viên A",
                    Email = "nva@company.vn",
                    DepartmentId = myDeptId,
                    DepartmentName = "Phòng Kỹ Thuật",
                    PositionName = "Developer",
                    IsActive = true
                }
            });

        var handler = new GetPagedEmployeesQueryHandler(
            empRepo.Object,
            NullLogger<GetPagedEmployeesQueryHandler>.Instance,
            currentUser.Object);

        // Cố tình truyền DepartmentId của phòng khác và IncludeInactive = true
        var res = await handler.Handle(
            new GetPagedEmployeesQuery(PageNumber: 1, PageSize: 10, DepartmentId: otherDeptId, IncludeInactive: true),
            CancellationToken.None);

        Assert.True(res.IsSuccess);
        Assert.Equal(myDeptId, capturedDepartmentId);
        Assert.False(capturedIncludeInactive);
        Assert.Single(res.Value!.Items);
    }

    [Fact]
    public async Task DepartmentEndpoints_WhenCalledByEmployeeRole_ReturnForbidden403()
    {
        var employeeUserId = Guid.NewGuid();
        var deptId = Guid.NewGuid();

        var employeeUser = new Mock<ICurrentUser>();
        employeeUser.Setup(u => u.UserId).Returns(employeeUserId);
        employeeUser.Setup(u => u.IsAdmin).Returns(false);

        var deptRepo = new Mock<IDepartmentRepository>();
        var memberRepo = new Mock<IDepartmentMemberRepository>();
        var empRepo = new Mock<IEmployeeProfileRepository>();
        var uow = new Mock<IUnitOfWork>();
        var access = new Mock<IDepartmentAccessService>();

        // 1. GET /api/v1/departments/get-all -> 403 Forbidden
        var getAllHandler = new GetAllDepartmentQueriesHandler(
            deptRepo.Object,
            memberRepo.Object,
            empRepo.Object,
            employeeUser.Object);
        var getAllRes = await getAllHandler.Handle(
            new GetAllDepartmentQueries(null, null, null, null, null, null, null, "Name", false, 1, 10),
            CancellationToken.None);
        Assert.True(getAllRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, getAllRes.Error.Type);

        // 2. GET /api/v1/departments/get_by_id/{id} -> 403 Forbidden
        var getByIdHandler = new GetByIdDepartmentQueriesHandler(
            deptRepo.Object,
            uow.Object,
            memberRepo.Object,
            empRepo.Object,
            employeeUser.Object);
        var getByIdRes = await getByIdHandler.Handle(
            new GetByIdDepartmentQueries(deptId),
            CancellationToken.None);
        Assert.True(getByIdRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, getByIdRes.Error.Type);

        // 3. GET /api/v1/departments/{id}/members -> 403 Forbidden
        var getMembersHandler = new GetDepartmentMembersQueryHandler(
            deptRepo.Object,
            memberRepo.Object,
            access.Object);
        var getMembersRes = await getMembersHandler.Handle(
            new GetDepartmentMembersQuery(deptId),
            CancellationToken.None);
        Assert.True(getMembersRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, getMembersRes.Error.Type);
    }

    [Fact]
    public async Task DepartmentHeadWithEmployeeProfile_CanReadMembersOnlyInTheirDepartment()
    {
        var headId = Guid.NewGuid();
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(user => user.UserId).Returns(headId);
        currentUser.SetupGet(user => user.IsAdmin).Returns(false);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_dept_head_member_access_{Guid.NewGuid():N}")
            .Options;
        await using var db = new ApplicationDbContext(
            options,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            currentUser.Object);

        var department = Department.Create("HR", "Nhân sự", "", true).Value!;
        department.SetManager(headId);
        var otherDepartment = Department.Create("IT", "Kỹ thuật", "", true).Value!;
        var position = Position.Create("DEPARTMENT_MANAGER", "Trưởng phòng", "").Value!;
        var user = User.Register(
            Username.Create("department_head").Value!,
            Email.Create("department.head@example.invalid").Value!,
            PasswordCredential.Create("test-hash", "PBKDF2-SHA256"),
            "Department",
            "Head",
            Gender.Other).Value!;
        user.ActivateAsAdminCreatedAccount();
        var employeeProfile = EmployeeProfile.Create(
            user.Id,
            "EMP-HEAD",
            "Department Head",
            "department.head@example.invalid",
            department.Id,
            position.Id).Value!;

        db.Departments.AddRange(department, otherDepartment);
        db.Positions.Add(position);
        db.Users.Add(user);
        db.EmployeeProfiles.Add(employeeProfile);
        db.DepartmentMembers.Add(
            DepartmentMember.Create(department.Id, user.Id, DepartmentMemberRole.Head).Value!);
        await db.SaveChangesAsync();

        var accessService = new DepartmentAccessService(db, currentUser.Object);
        Assert.True(await accessService.CanManageDepartmentAsync(department.Id));
        Assert.False(await accessService.CanManageDepartmentAsync(otherDepartment.Id));

        var handler = new GetDepartmentMembersQueryHandler(
            new DepartmentRepository(db),
            new DepartmentMemberRepository(db),
            accessService);

        var result = await handler.Handle(
            new GetDepartmentMembersQuery(department.Id),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal(DepartmentMemberRole.Head, result.Value![0].Role);
        Assert.Equal(1, await db.EmployeeProfiles.CountAsync(profile => profile.UserId == user.Id));
    }

    [Fact]
    public async Task RemoveProjectMember_BlocksAllProjectAccessEvenForDeptManager_AndClearsTaskAssigneesAcrossUserIdAndEmployeeProfileId()
    {
        var pmUserId = Guid.NewGuid();
        var deptHeadUserId = Guid.NewGuid();
        var devUserId = Guid.NewGuid();

        var activeCurrentUser = new Mock<ICurrentUser>();
        activeCurrentUser.SetupGet(u => u.UserId).Returns(pmUserId);
        activeCurrentUser.SetupGet(u => u.IsAdmin).Returns(false);

        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"etm_kick_member_access_{Guid.NewGuid():N}")
            .Options;

        await using var db = new ApplicationDbContext(
            opts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            activeCurrentUser.Object);

        // Phòng ban do deptHeadUserId làm Trưởng phòng, nhưng Dự án do pmUserId làm Quản lý dự án
        var dept = Department.Create("RD", "Phòng R&D", "R&D", true).Value!;
        dept.SetManager(deptHeadUserId);
        db.Departments.Add(dept);

        var posId = Guid.NewGuid();
        var deptHeadProfile = EmployeeProfile.Create(deptHeadUserId, "EMP001", "Trưởng Phòng R&D", "head@etm.local", dept.Id, posId).Value!;
        var devProfile = EmployeeProfile.Create(devUserId, "EMP002", "Lập Trình Viên", "dev@etm.local", dept.Id, posId).Value!;
        db.EmployeeProfiles.AddRange(deptHeadProfile, devProfile);

        var project = Project.Create(
            "PRJ900",
            "Dự án Bảo Mật",
            "Kiểm thử đuổi thành viên",
            dept.Id,
            pmUserId,
            DateTime.UtcNow.AddDays(-5),
            DateTime.UtcNow.AddDays(30),
            ProjectPriority.High).Value!;
        project.Start(pmUserId);
        project.EnsureManagerMember(pmUserId);
        project.AddMember(deptHeadUserId, ProjectMemberRole.Developer);
        project.AddMember(devUserId, ProjectMemberRole.Developer);
        db.Projects.Add(project);
        db.ProjectMembers.AddRange(project.Members);

        // Task 1: chỉ giao cho devProfile.Id (EmployeeProfile.Id khác User.Id!) -> khi đuổi devUserId phải về rỗng []!
        var soloTask = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Task đơn giao theo EmployeeProfileId", "", TaskType.Task, TaskPriority.High, pmUserId, null, null).Value!;
        var soloAssign = TaskAssignment.Create(soloTask.Id, devProfile.Id, pmUserId).Value!;

        // Task 2: giao chung cho devUserId và pmUserId -> khi đuổi devUserId thì gỡ devUserId, giữ nguyên pmUserId
        var sharedTask = TaskItem.Create(
            project.Id, Guid.NewGuid(), Guid.NewGuid(),
            "Task phối hợp 2 người", "", TaskType.Task, TaskPriority.Medium, pmUserId, null, null).Value!;
        var sharedAssignDev = TaskAssignment.Create(sharedTask.Id, devUserId, pmUserId).Value!;
        var sharedAssignPm = TaskAssignment.Create(sharedTask.Id, pmUserId, pmUserId).Value!;

        db.TaskItems.AddRange(soloTask, sharedTask);
        db.TaskAssignments.AddRange(soloAssign, sharedAssignDev, sharedAssignPm);
        await db.SaveChangesAsync();

        var accessForPm = new ProjectAccessService(db, activeCurrentUser.Object);
        var projectRepoForPm = new ProjectRepository(db, accessForPm, activeCurrentUser.Object);
        var taskAssignRepo = new TaskAssignmentRepository(db);
        var taskItemRepo = new TaskItemRepository(db, accessForPm);
        var uow = new UnitOfWork(db);

        // Trước khi đuổi: cả devUserId và deptHeadUserId đều nhìn thấy dự án
        var devUserMock = new Mock<ICurrentUser>();
        devUserMock.SetupGet(u => u.UserId).Returns(devUserId);
        devUserMock.SetupGet(u => u.IsAdmin).Returns(false);
        var devAccess = new ProjectAccessService(db, devUserMock.Object);
        Assert.True(await devAccess.CanAccessAsync(project.Id, ProjectAction.View));

        var headUserMock = new Mock<ICurrentUser>();
        headUserMock.SetupGet(u => u.UserId).Returns(deptHeadUserId);
        headUserMock.SetupGet(u => u.IsAdmin).Returns(false);
        var headAccess = new ProjectAccessService(db, headUserMock.Object);
        Assert.True(await headAccess.CanAccessAsync(project.Id, ProjectAction.View));

        // Thực hiện đuổi cả devUserId và deptHeadUserId khỏi dự án
        var removeHandler = new RemoveProjectMemberCommandHandler(
            projectRepoForPm,
            taskAssignRepo,
            taskItemRepo,
            new Mock<IAuditTrail>().Object,
            new Mock<IActivityTrail>().Object,
            uow,
            activeCurrentUser.Object,
            new Mock<IPublisher>().Object);

        var kickDevRes = await removeHandler.Handle(new RemoveProjectMemberCommand(project.Id, devUserId, "Unassign"), CancellationToken.None);
        var kickHeadRes = await removeHandler.Handle(new RemoveProjectMemberCommand(project.Id, deptHeadUserId, "Unassign"), CancellationToken.None);
        Assert.True(kickDevRes.IsSuccess);
        Assert.True(kickHeadRes.IsSuccess);

        // 1. Kiểm tra truy cập dự án sau khi bị đuổi: CẢ devUserId LẪN deptHeadUserId đều mất hoàn toàn quyền GET danh sách & GET chi tiết dự án!
        Assert.False(await devAccess.CanAccessAsync(project.Id, ProjectAction.View));
        Assert.Empty(await devAccess.ApplyScope(db.Projects.AsNoTracking()).ToListAsync());

        Assert.False(await headAccess.CanAccessAsync(project.Id, ProjectAction.View));
        Assert.Empty(await headAccess.ApplyScope(db.Projects.AsNoTracking()).ToListAsync());

        var devProjectRepo = new ProjectRepository(db, devAccess, devUserMock.Object);
        Assert.Null(await devProjectRepo.GetDetailAsync(project.Id));

        // 2. Kiểm tra Assignee trên Task sau khi đuổi:
        // - soloTask (chỉ giao cho người bị đuổi, dù lưu bằng EmployeeProfile.Id) -> danh sách active Assignees TRỞ VỀ RỖNG!
        var activeSoloAssignees = await db.TaskAssignments.AsNoTracking()
            .Where(a => a.TaskId == soloTask.Id && a.IsActive)
            .ToListAsync();
        Assert.Empty(activeSoloAssignees);

        // - sharedTask (giao cho cả devUserId và pmUserId) -> gỡ sạch devUserId, chỉ còn lại pmUserId!
        var activeSharedAssignees = await db.TaskAssignments.AsNoTracking()
            .Where(a => a.TaskId == sharedTask.Id && a.IsActive)
            .Select(a => a.EmployeeId)
            .ToListAsync();
        var remainingAssignee = Assert.Single(activeSharedAssignees);
        Assert.Equal(pmUserId, remainingAssignee);
    }

    [Fact]
    public async Task ProjectMemberWithProjectManagerRole_AndDeptManager_CanUpdateProjectAndTaskDates_WhileDeveloperIsBlocked()
    {
        var dbOpts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"PmRoleAndTaskDate_{Guid.NewGuid()}")
            .Options;
        var seedCurrentUser = new Mock<ICurrentUser>();
        await using var db = new ApplicationDbContext(
            dbOpts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            seedCurrentUser.Object);

        var dept = Department.Create("DEP_PM", "Phòng Dự Án", "Mô tả", true).Value!;
        var primaryPmUserId = Guid.NewGuid();
        var deptHeadUserId = Guid.NewGuid();
        var developerUserId = Guid.NewGuid();

        dept.SetManager(deptHeadUserId);
        db.Departments.Add(dept);
        db.DepartmentMembers.Add(DepartmentMember.Create(dept.Id, deptHeadUserId, DepartmentMemberRole.Head).Value!);

        var empRole = Domain.Entities.Identity.Role.Create(
            Domain.Common.ValueObjects.RoleCode.Create("EMPLOYEE").Value!,
            "Nhân viên",
            "Employee").Value!;
        var pmRoleUser = Domain.Entities.Identity.User.Register(
            Domain.Common.ValueObjects.Username.Create("pmroleuser").Value!,
            Domain.Common.ValueObjects.Email.Create("pmrole@company.vn").Value!,
            Domain.Common.ValueObjects.PasswordCredential.Create("Hash123456!", "PBKDF2-SHA256"),
            "PM",
            "Role",
            Domain.Enums.IdentityEnum.Gender.Male).Value!;
        pmRoleUser.ActivateAsAdminCreatedAccount();
        pmRoleUser.AssignRole(empRole.Id);
        db.Roles.Add(empRole);
        db.Users.Add(pmRoleUser);

        var leadPosition = Position.Create("TEAM_LEAD", "Team Lead", "Trưởng nhóm dự án").Value!;
        db.Positions.Add(leadPosition);
        var pmProfile = EmployeeProfile.Create(
            pmRoleUser.Id,
            "EMP_PM_ROLE",
            "PM Role",
            "pmrole@company.vn",
            dept.Id,
            leadPosition.Id).Value!;
        db.EmployeeProfiles.Add(pmProfile);
        db.DepartmentMembers.Add(DepartmentMember.Create(dept.Id, pmRoleUser.Id, DepartmentMemberRole.Member).Value!);

        var project = Project.Create(
            "PRJ_PM_ROLE",
            "Dự án phân quyền PM Role",
            "Mô tả",
            dept.Id,
            pmRoleUser.Id,
            DateTime.UtcNow.Date,
            DateTime.UtcNow.Date.AddDays(30),
            ProjectPriority.Medium).Value!;
        project.Start(pmRoleUser.Id);
        db.Projects.Add(project);

        db.ProjectMembers.Add(ProjectMember.Create(project.Id, pmRoleUser.Id, ProjectMemberRole.ProjectManager).Value!);
        db.ProjectMembers.Add(ProjectMember.Create(project.Id, developerUserId, ProjectMemberRole.Developer).Value!);

        var board = KanbanBoard.Create(project.Id, "Board", "Desc").Value!;
        board.CreateDefaultColumns();
        db.KanbanBoards.Add(board);
        var todoCol = board.Columns.First(c => c.ColumnType == Domain.Enums.KanbanEnum.ColumnType.Todo);

        var task = TaskItem.Create(
            project.Id,
            board.Id,
            todoCol.Id,
            "Task cần chỉnh ngày",
            "Mô tả",
            TaskType.Task,
            TaskPriority.Medium,
            primaryPmUserId,
            DateTime.UtcNow.Date.AddDays(1),
            DateTime.UtcNow.Date.AddDays(5)).Value!;
        db.TaskItems.Add(task);

        await db.SaveChangesAsync();

        // 1. PermissionChecker phải cấp PROJECT.UPDATE, PROJECT.CLOSE, PROJECT.REOPEN cho user có ProjectMemberRole.ProjectManager
        var userRepo = new UserRepository(db, new Mock<ILogger<UserRepository>>().Object);
        var permChecker = new PermissionChecker(userRepo, db);
        var pmPrincipal = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
        [
            new System.Security.Claims.Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.UniqueName, "pmroleuser"),
            new System.Security.Claims.Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, pmRoleUser.Id.ToString())
        ], "TestAuth"));

        Assert.True(await permChecker.HasPermissionAsync(pmPrincipal, "PROJECT.UPDATE"));
        Assert.True(await permChecker.HasPermissionAsync(pmPrincipal, "PROJECT.CLOSE"));
        Assert.True(await permChecker.HasPermissionAsync(pmPrincipal, "PROJECT.REOPEN"));

        // 2. ProjectAccessService.IsProjectManagerAsync trả về true cho cả ProjectMemberRole.ProjectManager lẫn Trưởng phòng, và false cho Developer
        var pmCurrentUser = new Mock<ICurrentUser>();
        pmCurrentUser.SetupGet(u => u.UserId).Returns(pmRoleUser.Id);
        pmCurrentUser.SetupGet(u => u.IsAdmin).Returns(false);
        var pmAccess = new ProjectAccessService(db, pmCurrentUser.Object);

        Assert.True(await pmAccess.IsProjectManagerAsync(project.Id, pmRoleUser.Id));
        Assert.True(await pmAccess.IsProjectManagerAsync(project.Id, deptHeadUserId));
        Assert.False(await pmAccess.IsProjectManagerAsync(project.Id, developerUserId));

        // 3. User có ProjectMemberRole.ProjectManager sửa được ngày Project (UpdateProjectCommandHandler)
        var projectRepo = new ProjectRepository(db, pmAccess, pmCurrentUser.Object);
        var taskRepo = new TaskItemRepository(db, pmAccess);
        var uow = new UnitOfWork(db);
        var updateProjHandler = new UpdateProjectCommandHandler(
            projectRepo, taskRepo, pmCurrentUser.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            uow, new Mock<IPublisher>().Object, null, pmAccess);

        var newProjectEnd = DateTime.UtcNow.Date.AddDays(45);
        var updateProjRes = await updateProjHandler.Handle(
            new Application.Features.Projects.Commands.UpdateProject.UpdateProjectCommand(
                project.Id, project.Name, project.Description, project.StartDate, newProjectEnd, project.Priority),
            CancellationToken.None);
        Assert.True(updateProjRes.IsSuccess);
        Assert.Equal(newProjectEnd, project.EndDate);

        // 4. Cả user có ProjectMemberRole.ProjectManager LẪN Trưởng phòng đều sửa được StartDate/DueDate của Task (UpdateTaskCommandHandler)
        var scheduleMock = new Mock<Application.Common.Services.ITaskScheduleValidator>();
        scheduleMock.Setup(s => s.ValidateTaskScheduleAsync(
                project, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), false, task.Id, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Domain.Common.Results.Result.Success<IReadOnlyList<string>>(Array.Empty<string>()));

        var updateTaskByPmRole = new UpdateTaskCommandHandler(
            taskRepo, projectRepo, pmAccess, scheduleMock.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            uow, pmCurrentUser.Object, new Mock<IPublisher>().Object);

        var pmDueDate = DateTime.UtcNow.Date.AddDays(10);
        var taskRes1 = await updateTaskByPmRole.Handle(
            new UpdateTaskCommand(task.Id, task.Title, task.Description, task.Priority, task.StartDate, pmDueDate),
            CancellationToken.None);
        Assert.True(taskRes1.IsSuccess);
        Assert.Equal(pmDueDate, task.DueDate);

        var headCurrentUser = new Mock<ICurrentUser>();
        headCurrentUser.SetupGet(u => u.UserId).Returns(deptHeadUserId);
        headCurrentUser.SetupGet(u => u.IsAdmin).Returns(false);
        var headAccess = new ProjectAccessService(db, headCurrentUser.Object);

        var updateTaskByDeptHead = new UpdateTaskCommandHandler(
            taskRepo, projectRepo, headAccess, scheduleMock.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            uow, headCurrentUser.Object, new Mock<IPublisher>().Object);

        var headDueDate = DateTime.UtcNow.Date.AddDays(12);
        var taskRes2 = await updateTaskByDeptHead.Handle(
            new UpdateTaskCommand(task.Id, task.Title, task.Description, task.Priority, task.StartDate, headDueDate),
            CancellationToken.None);
        Assert.True(taskRes2.IsSuccess);
        Assert.Equal(headDueDate, task.DueDate);

        // 5. Developer thường vẫn bị chặn Task.FieldUpdateForbidden
        var devCurrentUser = new Mock<ICurrentUser>();
        devCurrentUser.SetupGet(u => u.UserId).Returns(developerUserId);
        devCurrentUser.SetupGet(u => u.IsAdmin).Returns(false);
        var devAccess = new ProjectAccessService(db, devCurrentUser.Object);

        var updateTaskByDev = new UpdateTaskCommandHandler(
            taskRepo, projectRepo, devAccess, scheduleMock.Object,
            new Mock<IAuditTrail>().Object, new Mock<IActivityTrail>().Object,
            uow, devCurrentUser.Object, new Mock<IPublisher>().Object);

        var taskResDev = await updateTaskByDev.Handle(
            new UpdateTaskCommand(task.Id, task.Title, task.Description, task.Priority, task.StartDate, DateTime.UtcNow.Date.AddDays(20)),
            CancellationToken.None);
        Assert.True(taskResDev.IsFailure);
        Assert.Equal("Task.FieldUpdateForbidden", taskResDev.Error.Code);
    }

    [Fact]
    public async Task UpdatePosition_LocksPositionName_WhileAllowingDescriptionAndStatusUpdates()
    {
        var position = Position.Create("MANAGER", "Quản lý", "Mô tả ban đầu").Value!;
        var posRepo = new Mock<IPositionRepository>();
        posRepo.Setup(r => r.GetByIdAsync(position.Id, It.IsAny<CancellationToken>())).ReturnsAsync(position);

        var handler = new UpdatePositionCommandHandler(
            posRepo.Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<IAuditTrail>().Object,
            NullLogger<UpdatePositionCommandHandler>.Instance);

        // 1. Cố tình đổi tên chức vụ -> bị chặn Position.NameLocked
        var renameRes = await handler.Handle(new UpdatePositionCommand
        {
            Id = position.Id,
            Code = "MANAGER",
            Name = "Tên khác",
            Description = "Mô tả mới",
            IsActive = true
        }, CancellationToken.None);

        Assert.True(renameRes.IsFailure);
        Assert.Equal("Position.NameLocked", renameRes.Error.Code);
        Assert.Equal("Quản lý", position.Name);

        // 2. Giữ nguyên tên chức vụ, chỉ sửa mô tả -> thành công
        var validRes = await handler.Handle(new UpdatePositionCommand
        {
            Id = position.Id,
            Code = "MANAGER",
            Name = "Quản lý",
            Description = "Mô tả đã cập nhật",
            IsActive = true
        }, CancellationToken.None);

        Assert.True(validRes.IsSuccess);
        Assert.Equal("Quản lý", position.Name);
        Assert.Equal("Mô tả đã cập nhật", position.Description);
    }

    [Fact]
    public async Task CreateAndUpdatePosition_SupportsSharedAndDepartmentScopedPositions()
    {
        var dbOpts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"PositionScope_{Guid.NewGuid()}")
            .Options;
        await using var db = new ApplicationDbContext(
            dbOpts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);

        var dept = Department.Create("ENG", "Phòng Kỹ Thuật", "Engineering", true).Value!;
        db.Departments.Add(dept);
        await db.SaveChangesAsync();

        var posRepo = new PositionRepository(db);
        var deptRepo = new DepartmentRepository(db);
        var uow = new UnitOfWork(db);

        var createHandler = new CreatePositionCommandHandler(
            posRepo,
            uow,
            new Mock<IAuditTrail>().Object,
            NullLogger<CreatePositionCommandHandler>.Instance,
            deptRepo);

        // 1. Tạo chức vụ dùng chung (DepartmentId = null)
        var sharedRes = await createHandler.Handle(new CreatePositionCommand
        {
            Code = "STAFF_SHARED",
            Name = "Nhân viên dùng chung",
            Description = "Dùng chung toàn công ty",
            DepartmentId = null
        }, CancellationToken.None);

        Assert.True(sharedRes.IsSuccess);
        var sharedPos = await posRepo.GetByCodeAsync("STAFF_SHARED");
        Assert.NotNull(sharedPos);
        Assert.Null(sharedPos!.DepartmentId);

        // 2. Tạo chức vụ riêng cho phòng ban
        var scopedRes = await createHandler.Handle(new CreatePositionCommand
        {
            Code = "BACKEND_DEV",
            Name = "Backend Developer",
            Description = "Riêng phòng Kỹ Thuật",
            DepartmentId = dept.Id
        }, CancellationToken.None);

        Assert.True(scopedRes.IsSuccess);
        var scopedPos = await posRepo.GetByCodeAsync("BACKEND_DEV");
        Assert.NotNull(scopedPos);
        Assert.Equal(dept.Id, scopedPos!.DepartmentId);

        // 3. Tạo chức vụ với DepartmentId không tồn tại -> thất bại
        var invalidDeptRes = await createHandler.Handle(new CreatePositionCommand
        {
            Code = "INVALID_DEPT_POS",
            Name = "Chức vụ lỗi",
            Description = "Phòng ban không tồn tại",
            DepartmentId = Guid.NewGuid()
        }, CancellationToken.None);

        Assert.True(invalidDeptRes.IsFailure);

        // 4. Cập nhật chức vụ riêng phòng thành dùng chung (DepartmentId = null)
        var updateHandler = new UpdatePositionCommandHandler(
            posRepo,
            uow,
            new Mock<IAuditTrail>().Object,
            NullLogger<UpdatePositionCommandHandler>.Instance,
            deptRepo);

        var updateRes = await updateHandler.Handle(new UpdatePositionCommand
        {
            Id = scopedPos.Id,
            Code = scopedPos.Code,
            Name = scopedPos.Name,
            Description = "Chuyển sang dùng chung",
            IsActive = true,
            DepartmentId = null
        }, CancellationToken.None);

        Assert.True(updateRes.IsSuccess);
        var reloaded = await posRepo.GetByIdAsync(scopedPos.Id);
        Assert.NotNull(reloaded);
        Assert.Null(reloaded!.DepartmentId);
    }

    [Fact]
    public async Task GetAllPositions_MapsDepartmentIdAndDepartmentName()
    {
        var dbOpts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"GetAllPositionsScope_{Guid.NewGuid()}")
            .Options;
        await using var db = new ApplicationDbContext(
            dbOpts,
            new Mock<IMediator>().Object,
            new Mock<ILogger<ApplicationDbContext>>().Object,
            new Mock<ICurrentUser>().Object);

        var dept = Department.Create("QA_DEPT", "Phòng Kiểm Thử", "QA", true).Value!;
        db.Departments.Add(dept);

        var sharedPos = Position.Create("INTERN", "Thực tập sinh", "Dùng chung", departmentId: null).Value!;
        var qaPos = Position.Create("QA_ENG", "Kỹ sư QA", "Riêng phòng QA", departmentId: dept.Id).Value!;
        db.Positions.AddRange(sharedPos, qaPos);
        await db.SaveChangesAsync();

        var posRepo = new PositionRepository(db);
        var queryHandler = new GetAllPositionsQueryHandler(
            posRepo,
            NullLogger<GetAllPositionsQueryHandler>.Instance);

        var result = await queryHandler.Handle(new GetAllPositionsQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var sharedDto = Assert.Single(result.Value!, x => x.Code == "INTERN");
        Assert.Null(sharedDto.DepartmentId);
        Assert.Null(sharedDto.DepartmentName);

        var qaDto = Assert.Single(result.Value!, x => x.Code == "QA_ENG");
        Assert.Equal(dept.Id, qaDto.DepartmentId);
        Assert.Equal("Phòng Kiểm Thử", qaDto.DepartmentName);
    }
}
