using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncExistingEmployeesToDepartmentMembers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Đồng bộ nhân viên hiện có vào bảng DepartmentMembers
            migrationBuilder.Sql(@"
                INSERT INTO ""DepartmentMembers"" (""Id"", ""DepartmentId"", ""UserId"", ""Role"", ""JoinedDate"", ""IsActive"")
                SELECT 
                    gen_random_uuid(), 
                    ep.""DepartmentId"", 
                    ep.""UserId"", 
                    CASE 
                        WHEN d.""ManagerUserId"" = ep.""UserId"" THEN 1
                        ELSE 3
                    END as ""Role"",
                    COALESCE(ep.""JoinedDate"", NOW()) as ""JoinedDate"",
                    ep.""IsActive""
                FROM ""EmployeeProfiles"" ep
                JOIN ""Departments"" d ON d.""Id"" = ep.""DepartmentId""
                WHERE NOT EXISTS (
                    SELECT 1 FROM ""DepartmentMembers"" dm 
                    WHERE dm.""DepartmentId"" = ep.""DepartmentId"" AND dm.""UserId"" = ep.""UserId""
                );
            ");

            // 2. Thêm các permission cho Department Member
            migrationBuilder.Sql(@"
                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'DEPARTMENT_MEMBER.VIEW', 'DEPARTMENT_MEMBER', 'VIEW', 'View Department Members', 'Xem danh sách thành viên phòng ban', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'DEPARTMENT_MEMBER.VIEW');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'DEPARTMENT_MEMBER.ADD', 'DEPARTMENT_MEMBER', 'ADD', 'Add Department Member', 'Thêm thành viên vào phòng ban', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'DEPARTMENT_MEMBER.ADD');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'DEPARTMENT_MEMBER.CHANGE_ROLE', 'DEPARTMENT_MEMBER', 'CHANGE_ROLE', 'Change Department Member Role', 'Thay đổi vai trò thành viên trong phòng ban', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'DEPARTMENT_MEMBER.CHANGE_ROLE');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'DEPARTMENT_MEMBER.REMOVE', 'DEPARTMENT_MEMBER', 'REMOVE', 'Remove Department Member', 'Xóa thành viên khỏi phòng ban', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'DEPARTMENT_MEMBER.REMOVE');
            ");

            // 3. Gán quyền cho SUPER_ADMIN và ADMINS
            migrationBuilder.Sql(@"
                INSERT INTO ""RolePermissions"" (""Id"", ""RoleId"", ""PermissionId"", ""AssignedAt"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), r.""Id"", p.""Id"", NOW(), NOW(), false
                FROM ""Roles"" r
                CROSS JOIN ""Permissions"" p
                WHERE r.""Code"" IN ('SUPER_ADMIN', 'ADMINS')
                  AND p.""Code"" LIKE 'DEPARTMENT_MEMBER.%'
                  AND NOT EXISTS (
                      SELECT 1 FROM ""RolePermissions"" rp
                      WHERE rp.""RoleId"" = r.""Id"" AND rp.""PermissionId"" = p.""Id""
                  );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                DELETE FROM ""RolePermissions""
                WHERE ""PermissionId"" IN (
                    SELECT ""Id"" FROM ""Permissions"" WHERE ""Code"" LIKE 'DEPARTMENT_MEMBER.%'
                );

                DELETE FROM ""Permissions"" WHERE ""Code"" LIKE 'DEPARTMENT_MEMBER.%';

                DELETE FROM ""DepartmentMembers"";
            ");
        }
    }
}
