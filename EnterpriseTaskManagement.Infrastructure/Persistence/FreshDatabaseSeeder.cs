using System.Reflection;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Entities.Identity;
using EnterpriseTaskManagement.Domain.Entities.Organization;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Infrastructure.Persistence;

public static class FreshDatabaseSeeder
{
    public static void SeedIfNeeded(
        ApplicationDbContext db,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        ILogger logger)
    {
        using var tx = db.Database.BeginTransaction();

        // 1. Bảo đảm mọi Permission trong PermissionConstants đều tồn tại
        var existingPermissions = db.Permissions.ToList();
        var existingCodes = existingPermissions
            .Select(p => p.Code.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var constantCodes = typeof(PermissionConstants)
            .GetNestedTypes(BindingFlags.Public | BindingFlags.Static)
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => f.GetRawConstantValue() as string)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var code in constantCodes)
        {
            if (code is null || existingCodes.Contains(code))
            {
                continue;
            }

            var parts = code.Split('.', 2, StringSplitOptions.RemoveEmptyEntries);
            var module = parts.Length > 0 ? parts[0] : "SYSTEM";
            var action = parts.Length > 1 ? parts[1] : "ACCESS";
            var created = Permission.Create(code, module, action, code, $"Quyền {code}");
            if (created.IsSuccess && created.Value is not null)
            {
                db.Permissions.Add(created.Value);
                existingPermissions.Add(created.Value);
                existingCodes.Add(code);
            }
        }

        if (db.ChangeTracker.HasChanges())
        {
            db.SaveChanges();
        }

        // 2. Bảo đảm 3 vai trò hệ thống (SUPER_ADMIN, ADMINS, EMPLOYEE) tồn tại
        var roles = db.Roles
            .Include(r => r.RolePermissions)
            .ToList();

        Role? EnsureRole(string code, string displayName, string description)
        {
            var role = roles.FirstOrDefault(r => r.Code.Value.Equals(code, StringComparison.OrdinalIgnoreCase));
            if (role is not null)
            {
                return role;
            }

            var roleCode = RoleCode.Create(code);
            if (roleCode.IsFailure || roleCode.Value is null)
            {
                return null;
            }

            var created = Role.Create(roleCode.Value, displayName, description);
            if (created.IsSuccess && created.Value is not null)
            {
                db.Roles.Add(created.Value);
                roles.Add(created.Value);
                return created.Value;
            }

            return null;
        }

        var superAdminRole = EnsureRole("SUPER_ADMIN", "Super Admin", "Quản trị tối cao toàn hệ thống");
        var adminsRole = EnsureRole("ADMINS", "Quản trị viên", "Quản trị vận hành doanh nghiệp");
        var employeeRole = EnsureRole("EMPLOYEE", "Nhân viên", "Nhân viên thực hiện công việc");

        if (db.ChangeTracker.HasChanges())
        {
            db.SaveChanges();
        }

        // 3. Gán quyền mặc định cho các Role
        if (superAdminRole is not null)
        {
            foreach (var perm in existingPermissions)
            {
                superAdminRole.AssignPermission(perm);
            }
        }

        if (adminsRole is not null && adminsRole.RolePermissions.Count == 0)
        {
            foreach (var perm in existingPermissions.Where(p =>
                         !p.Code.Value.StartsWith("ROLE.", StringComparison.OrdinalIgnoreCase) &&
                         !p.Code.Value.StartsWith("PERMISSION.", StringComparison.OrdinalIgnoreCase)))
            {
                adminsRole.AssignPermission(perm);
            }
        }

        if (employeeRole is not null && employeeRole.RolePermissions.Count == 0)
        {
            var employeeAllowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PermissionConstants.Auth.ChangePassword,
                PermissionConstants.Project.View,
                PermissionConstants.Project.ViewDetail,
                PermissionConstants.Department.View,
                PermissionConstants.Employee.View,
                PermissionConstants.Employee.ViewDetail,
                PermissionConstants.Task.View,
                PermissionConstants.Task.Create,
                PermissionConstants.Task.Update,
                PermissionConstants.Task.Move,
                PermissionConstants.Task.Assign,
                PermissionConstants.Task.Comment,
                PermissionConstants.Chat.View,
                PermissionConstants.Chat.CreateGroup,
            };

            foreach (var perm in existingPermissions.Where(p => employeeAllowed.Contains(p.Code.Value)))
            {
                employeeRole.AssignPermission(perm);
            }
        }

        // 4. Bảo đảm 2 chức vụ cơ bản tồn tại cho nhập nhân viên lần đầu
        var existingPositionCodes = db.Positions
            .Select(p => p.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!existingPositionCodes.Contains("MANAGER"))
        {
            var mgr = Position.Create("MANAGER", "Trưởng phòng", "Quản lý / Trưởng phòng ban");
            if (mgr.IsSuccess && mgr.Value is not null)
            {
                db.Positions.Add(mgr.Value);
            }
        }

        if (!existingPositionCodes.Contains("STAFF"))
        {
            var staff = Position.Create("STAFF", "Nhân viên", "Nhân viên chuyên môn");
            if (staff.IsSuccess && staff.Value is not null)
            {
                db.Positions.Add(staff.Value);
            }
        }

        // 5. Nếu Database hoàn toàn trống User -> tạo tài khoản SUPER_ADMIN khởi tạo ban đầu
        if (!db.Users.Any() && superAdminRole is not null)
        {
            var adminUsername = configuration["Seed:AdminUsername"] ?? "admin";
            var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@company.local";
            var adminPassword = configuration["Seed:AdminPassword"] ?? "Admin@123456";

            var usernameVo = Username.Create(adminUsername);
            var emailVo = Domain.Common.ValueObjects.Email.Create(adminEmail);

            if (usernameVo.IsSuccess && usernameVo.Value is not null &&
                emailVo.IsSuccess && emailVo.Value is not null)
            {
                var hash = passwordHasher.Hash(adminPassword);
                var cred = PasswordCredential.Create(hash, "PBKDF2-SHA256");
                var createdUser = User.Register(
                    usernameVo.Value,
                    emailVo.Value,
                    cred,
                    "Quản trị",
                    "Hệ thống",
                    Gender.Other);

                if (createdUser.IsSuccess && createdUser.Value is not null)
                {
                    var adminUser = createdUser.Value;
                    adminUser.ActivateAsAdminCreatedAccount();
                    adminUser.AssignRole(superAdminRole.Id);
                    db.Users.Add(adminUser);

                    logger.LogWarning(
                        "Đã khởi tạo tài khoản SUPER_ADMIN mặc định cho database mới: username='{Username}', email='{Email}'. Vui lòng đổi mật khẩu ngay sau lần đăng nhập đầu tiên!",
                        adminUsername,
                        adminEmail);
                }
            }
        }

        db.SaveChanges();
        tx.Commit();
    }
}
