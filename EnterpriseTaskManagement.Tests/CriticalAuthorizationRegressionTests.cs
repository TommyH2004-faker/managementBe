using System.Linq.Expressions;
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Authorization.Users.Roles.Commands.UpdateUserRoles;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Features.Chat;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.DeleteEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Command.UpdateEmployee;
using EnterpriseTaskManagement.Application.Handle.Employee.Queries.GetAllEmployee;
using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;
using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EnterpriseTaskManagement.Tests;

public sealed class CriticalAuthorizationRegressionTests
{
    [Fact]
    public async Task UpdateUserAccess_RejectsRoleEscalationWithoutRoleAssignmentAuthority()
    {
        var target = CreateUser("target", "target@example.test");
        var actor = CreateUserWithPermissions(
            "actor",
            "actor@example.test",
            PermissionConstants.User.Update);
        var superAdminRole = CreateRole("SUPER_ADMIN");
        var users = CreateUserRepository(target, actor);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(x => x.GetByIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { superAdminRole });
        var permissions = new Mock<IPermissionRepository>();
        permissions.Setup(x => x.GetByIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Permission>());
        var unitOfWork = new Mock<IUnitOfWork>();

        var handler = new UpdateUserAccessCommandHandler(
            users.Object,
            roles.Object,
            new Mock<IAuditTrail>().Object,
            unitOfWork.Object,
            permissions.Object,
            null,
            CreateCurrentUser(actor.Id).Object,
            CreateUserSessions().Object);

        var result = await handler.Handle(
            AccessCommand(target, superAdminRole.Id),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateUserAccess_RejectsUnverifiedReplacementEmail()
    {
        var target = CreateUser("target", "old@example.test");
        var employeeRole = CreateRole("EMPLOYEE");
        AttachRole(target, employeeRole);
        var actor = CreateUserWithPermissions(
            "actor",
            "actor@example.test",
            PermissionConstants.User.Update);
        var users = CreateUserRepository(target, actor);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(x => x.GetByIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { employeeRole });
        var permissions = new Mock<IPermissionRepository>();
        permissions.Setup(x => x.GetByIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Permission>());
        var unitOfWork = new Mock<IUnitOfWork>();

        var handler = new UpdateUserAccessCommandHandler(
            users.Object,
            roles.Object,
            new Mock<IAuditTrail>().Object,
            unitOfWork.Object,
            permissions.Object,
            null,
            CreateCurrentUser(actor.Id).Object,
            CreateUserSessions().Object);
        var command = AccessCommand(target, employeeRole.Id) with
        {
            Email = "unverified@example.test"
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetAllEmployees_RejectsRequestedDepartmentOutsideCallerScope()
    {
        var callerId = Guid.NewGuid();
        var departmentA = Guid.NewGuid();
        var departmentB = Guid.NewGuid();
        var callerProfile = EmployeeProfile.Create(
            callerId,
            "EMP001",
            "Caller",
            "caller@example.test",
            departmentA,
            Guid.NewGuid()).Value!;
        var currentUser = CreateCurrentUser(callerId);

        var employees = new Mock<IEmployeeProfileRepository>();
        employees.Setup(x => x.GetByUserIdAsync(callerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(callerProfile);
        employees.Setup(x => x.GetAllAsync(
                It.IsAny<string?>(),
                It.IsAny<Guid?>(),
                It.IsAny<Guid?>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                EmployeeDto(callerId, departmentA, "Caller")
            });

        var userRepository = new Mock<IUserRepository>();
        userRepository.Setup(x => x.GetByIdWithRolesAndPermissionsAsync(
                callerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateUser("caller", "caller@example.test"));
        var departments = CreateEmptyDepartmentRepository();
        var handler = new GetAllEmployeesQueryHandler(
            employees.Object,
            NullLogger<GetAllEmployeesQueryHandler>.Instance,
            currentUser.Object,
            userRepository.Object,
            departments.Object,
            new Mock<IDepartmentMemberRepository>().Object);

        var result = await handler.Handle(
            new GetAllEmployeesQuery(DepartmentId: departmentB),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
        employees.Verify(x => x.GetAllAsync(
                It.IsAny<string?>(),
                departmentB,
                It.IsAny<Guid?>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EmployeeSearch_RejectsCallerSuppliedDepartmentOutsideScope()
    {
        var callerId = Guid.NewGuid();
        var callerDepartmentId = Guid.NewGuid();
        var otherDepartmentId = Guid.NewGuid();
        var callerProfile = EmployeeProfile.Create(
            callerId,
            "EMP001",
            "Caller",
            "caller@example.test",
            callerDepartmentId,
            Guid.NewGuid()).Value!;
        var currentUser = CreateCurrentUser(callerId);

        var employeeRepository = new Mock<IEmployeeProfileRepository>();
        employeeRepository.Setup(x => x.GetByUserIdAsync(callerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(callerProfile);
        employeeRepository.Setup(x => x.GetAllAsync(
                It.IsAny<string?>(),
                It.IsAny<Guid?>(),
                It.IsAny<Guid?>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { EmployeeDto(callerId, callerDepartmentId, "Caller") });
        var userRepository = new Mock<IUserRepository>();
        userRepository.Setup(x => x.GetByIdWithRolesAndPermissionsAsync(
                callerId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateUser("caller", "caller@example.test"));
        var departments = CreateEmptyDepartmentRepository();
        var chats = new Mock<IChatRepository>();

        var handler = new SearchEmployeesQueryHandler(
            chats.Object,
            currentUser.Object,
            new Mock<IUnitOfWork>().Object,
            userRepository.Object,
            departments.Object,
            new Mock<IDepartmentMemberRepository>().Object,
            employeeRepository.Object);

        var result = await handler.Handle(
            new SearchEmployeesQuery(null, otherDepartmentId),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
        chats.VerifyNoOtherCalls();
    }

    [Fact]
    public void EmployeeSearchResult_ContainsOnlyChatDirectoryFields()
    {
        var propertyNames = typeof(EmployeeSearchItem)
            .GetProperties()
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(
            new[] { "AvatarUrl", "FullName", "UserId" },
            propertyNames);
    }

    [Fact]
    public async Task UpdateUserAccess_BlocksNonSuperAdminFromModifyingSuperAdmin_AndProtectsLastSuperAdmin()
    {
        var superAdminRole = CreateRole("SUPER_ADMIN");
        var employeeRole = CreateRole("EMPLOYEE");
        var targetSuperAdmin = CreateUser("root", "root@example.test");
        AttachRole(targetSuperAdmin, superAdminRole);

        var orgAdmin = CreateUserWithPermissions("orgadmin", "orgadmin@example.test", PermissionConstants.User.Update);
        var users = CreateUserRepository(targetSuperAdmin, orgAdmin);
        var roles = new Mock<IRoleRepository>();
        roles.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { employeeRole });
        var permissions = new Mock<IPermissionRepository>();
        permissions.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Permission>());
        var unitOfWork = new Mock<IUnitOfWork>();

        // 1. ORG_ADMIN không được sửa / khóa / hạ quyền tài khoản SUPER_ADMIN
        var handlerByOrgAdmin = new UpdateUserAccessCommandHandler(
            users.Object,
            roles.Object,
            new Mock<IAuditTrail>().Object,
            unitOfWork.Object,
            permissions.Object,
            null,
            CreateCurrentUser(orgAdmin.Id).Object,
            CreateUserSessions().Object);

        var blockedOrgAdmin = await handlerByOrgAdmin.Handle(
            AccessCommand(targetSuperAdmin, employeeRole.Id) with { Status = (int)UserStatus.Locked },
            CancellationToken.None);

        Assert.True(blockedOrgAdmin.IsFailure);
        Assert.Equal(ErrorType.Forbidden, blockedOrgAdmin.Error.Type);

        // 2. Chính SUPER_ADMIN cũng không được khóa hoặc gỡ vai trò của SUPER_ADMIN cuối cùng
        AttachRole(targetSuperAdmin, CreatePermissionRole("SUPER_ADMIN",
            PermissionConstants.User.Update, PermissionConstants.Role.AssignToUser));
        users.Setup(x => x.GetByIdWithRolesAndPermissionsAsync(targetSuperAdmin.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetSuperAdmin);
        users.Setup(x => x.CountActiveSuperAdminsAsync(targetSuperAdmin.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var handlerBySelf = new UpdateUserAccessCommandHandler(
            users.Object,
            roles.Object,
            new Mock<IAuditTrail>().Object,
            unitOfWork.Object,
            permissions.Object,
            null,
            CreateCurrentUser(targetSuperAdmin.Id).Object,
            CreateUserSessions().Object);

        var blockedLast = await handlerBySelf.Handle(
            AccessCommand(targetSuperAdmin, employeeRole.Id) with { Status = (int)UserStatus.Locked },
            CancellationToken.None);

        Assert.True(blockedLast.IsFailure);
        Assert.Equal("User.LastSuperAdmin", blockedLast.Error.Code);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateUserAccess_RevokesAllActiveSessions_WhenStatusOrRoleOrVerifiedEmailChanges()
    {
        var employeeRole = CreateRole("EMPLOYEE");
        var customRole = CreateRole("CUSTOM");
        var target = CreateUser("member", "old@example.test");
        AttachRole(target, employeeRole);

        var superAdmin = CreatePermissionRoleUser("super", "super@example.test", "SUPER_ADMIN",
            PermissionConstants.User.Update, PermissionConstants.Role.AssignToUser);

        var activeSession = UserSession.Create(target.Id, Guid.NewGuid(), "UA", "127.0.0.1", DateTime.UtcNow.AddDays(1)).Value!;
        var sessions = new Mock<IUserSessionRepository>();
        sessions.Setup(x => x.GetAllActiveSessionsByUserIdAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { activeSession });

        var users = CreateUserRepository(target, superAdmin);
        users.Setup(x => x.HasVerifiedEmailAsync(target.Id, "verified@example.test", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var roles = new Mock<IRoleRepository>();
        roles.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { customRole });
        var permissions = new Mock<IPermissionRepository>();
        permissions.Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Permission>());
        var unitOfWork = new Mock<IUnitOfWork>();

        var handler = new UpdateUserAccessCommandHandler(
            users.Object,
            roles.Object,
            new Mock<IAuditTrail>().Object,
            unitOfWork.Object,
            permissions.Object,
            null,
            CreateCurrentUser(superAdmin.Id).Object,
            sessions.Object);

        var res = await handler.Handle(
            AccessCommand(target, customRole.Id) with
            {
                Email = "verified@example.test",
                Status = (int)UserStatus.Inactive
            },
            CancellationToken.None);

        Assert.True(res.IsSuccess, res.IsFailure ? $"{res.Error.Code}: {res.Error.Description}" : string.Empty);
        Assert.True(activeSession.IsRevoked);
        sessions.Verify(x => x.Update(activeSession), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EmployeeDeleteAndUpdate_ProtectSuperAdminAccountFromNonSuperAdmin()
    {
        var superAdminRole = CreateRole("SUPER_ADMIN");
        var targetSuperAdmin = CreateUser("root", "root@example.test");
        AttachRole(targetSuperAdmin, superAdminRole);

        var deptId = Guid.NewGuid();
        var posId = Guid.NewGuid();
        var emp = EmployeeProfile.Create(targetSuperAdmin.Id, "EMP001", "Root Admin", "root@example.test", deptId, posId).Value!;

        var orgAdmin = CreateUserWithPermissions("orgadmin", "orgadmin@example.test",
            PermissionConstants.Employee.Delete, PermissionConstants.Employee.Update);

        var users = new Mock<IUserRepository>();
        users.Setup(x => x.GetByIdWithRolesAndPermissionsAsync(orgAdmin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(orgAdmin);
        users.Setup(x => x.GetByIdWithRolesAndPermissionsAsync(targetSuperAdmin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(targetSuperAdmin);

        var empRepo = new Mock<IEmployeeProfileRepository>();
        empRepo.Setup(x => x.GetByIdForUpdateAsync(emp.Id, It.IsAny<CancellationToken>())).ReturnsAsync(emp);

        var uow = new Mock<IUnitOfWork>();
        var currentUser = CreateCurrentUser(orgAdmin.Id);
        currentUser.SetupGet(x => x.IsAdmin).Returns(true);

        var deleteHandler = new DeleteEmployeeCommandHandler(
            empRepo.Object,
            users.Object,
            new Mock<IProjectRepository>().Object,
            new Mock<IDepartmentRepository>().Object,
            new Mock<IAuditTrail>().Object,
            uow.Object,
            currentUser.Object,
            CreateUserSessions().Object);

        var deleteRes = await deleteHandler.Handle(new DeleteEmployeeCommand(emp.Id), CancellationToken.None);
        Assert.True(deleteRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, deleteRes.Error.Type);

        var updateHandler = new UpdateEmployeeCommandHandler(
            empRepo.Object,
            users.Object,
            new Mock<IDepartmentRepository>().Object,
            new Mock<IDepartmentMemberRepository>().Object,
            new Mock<IPositionRepository>().Object,
            new Mock<IAuditTrail>().Object,
            uow.Object,
            currentUser.Object,
            CreateUserSessions().Object);

        var updateRes = await updateHandler.Handle(new UpdateEmployeeCommand
        {
            EmployeeId = emp.Id,
            EmployeeCode = "EMP001",
            FullName = "Root Admin",
            Email = "root@example.test",
            DepartmentId = deptId,
            PositionId = posId,
            IsActive = false
        }, CancellationToken.None);

        Assert.True(updateRes.IsFailure);
        Assert.Equal(ErrorType.Forbidden, updateRes.Error.Type);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Role CreatePermissionRole(string roleCode, params string[] permissionCodes)
    {
        var role = CreateRole(roleCode);
        var permProp = typeof(RolePermission).GetProperty(nameof(RolePermission.Permission))!;
        foreach (var permissionCode in permissionCodes)
        {
            var parts = permissionCode.Split('.');
            var permission = Permission.Create(permissionCode, parts[0], parts[1], permissionCode, permissionCode).Value!;
            role.AssignPermission(permission);
            var rp = role.RolePermissions.Single(x => x.PermissionId == permission.Id);
            permProp.SetValue(rp, permission);
        }
        return role;
    }

    private static User CreatePermissionRoleUser(string username, string email, string roleCode, params string[] permissionCodes)
    {
        var user = CreateUser(username, email);
        AttachRole(user, CreatePermissionRole(roleCode, permissionCodes));
        return user;
    }

    private static Mock<IUserRepository> CreateUserRepository(User target, User actor)
    {
        var users = new Mock<IUserRepository>();
        users.Setup(x => x.GetByIdAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        users.Setup(x => x.GetByIdWithRolesAndPermissionsAsync(actor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actor);
        users.Setup(x => x.ExistsByUsernameAsync(
                It.IsAny<string>(),
                target.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        users.Setup(x => x.ExistsByEmailAsync(
                It.IsAny<string>(),
                target.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        users.Setup(x => x.UpdateAsync(target, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        users.Setup(x => x.HasVerifiedEmailAsync(
                target.Id,
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        return users;
    }

    private static Mock<IUserSessionRepository> CreateUserSessions()
    {
        var sessions = new Mock<IUserSessionRepository>();
        sessions.Setup(x => x.GetAllActiveSessionsByUserIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<UserSession>());
        return sessions;
    }

    private static Mock<IDepartmentRepository> CreateEmptyDepartmentRepository()
    {
        var departments = new Mock<IDepartmentRepository>();
        departments.Setup(x => x.GetPagedAsync(
                It.IsAny<Expression<Func<Department, bool>>>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Department, object>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Department>());
        return departments;
    }

    private static Mock<ICurrentUser> CreateCurrentUser(Guid userId)
    {
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.SetupGet(x => x.IsAdmin).Returns(false);
        return currentUser;
    }

    private static UpdateUserAccessCommand AccessCommand(User target, Guid roleId) =>
        new(
            target.Id,
            target.Username.Value,
            target.Email.Value,
            target.FullName,
            (int)target.Status,
            new[] { roleId },
            new Dictionary<Guid, IReadOnlyCollection<Guid>>());

    private static User CreateUser(string username, string email)
    {
        var result = User.Register(
            Username.Create(username).Value!,
            Email.Create(email).Value!,
            PasswordCredential.Create("test-hash", "test"),
            "Test",
            "User",
            Gender.Other);
        var user = result.Value!;
        user.ActivateAsAdminCreatedAccount();
        return user;
    }

    private static User CreateUserWithPermissions(
        string username,
        string email,
        params string[] permissionCodes)
    {
        var user = CreateUser(username, email);
        var role = CreatePermissionRole("ORG_ADMIN", permissionCodes);
        AttachRole(user, role);
        return user;
    }

    private static void AttachRole(User user, Role role)
    {
        user.AssignRole(role.Id);
        typeof(UserRole)
            .GetProperty(nameof(UserRole.Role))!
            .SetValue(user.UserRoles.Single(userRole => userRole.RoleId == role.Id), role);
    }

    private static Role CreateRole(string code) =>
        Role.Create(RoleCode.Create(code).Value!, code, "Test role").Value!;

    private static EmployeeResponseDto EmployeeDto(Guid id, Guid departmentId, string name) =>
        new()
        {
            Id = id,
            UserId = id,
            EmployeeCode = "EMP",
            FullName = name,
            Email = $"{name.Replace(" ", string.Empty)}@example.test",
            Username = name,
            DepartmentId = departmentId,
            DepartmentName = name,
            PositionId = Guid.NewGuid(),
            PositionCode = "STAFF",
            PositionName = "Staff",
            IsActive = true
        };
}
