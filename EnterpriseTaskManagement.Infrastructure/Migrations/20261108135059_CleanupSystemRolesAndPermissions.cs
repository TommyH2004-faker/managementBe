using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CleanupSystemRolesAndPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Xóa Role thừa DEPARTMENT_MANAGER và MANAGER
            migrationBuilder.Sql(@"
                DELETE FROM ""RolePermissions""
                WHERE ""RoleId"" IN (SELECT ""Id"" FROM ""Roles"" WHERE ""Code"" IN ('DEPARTMENT_MANAGER', 'MANAGER'));

                DELETE FROM ""UserRoles""
                WHERE ""RoleId"" IN (SELECT ""Id"" FROM ""Roles"" WHERE ""Code"" IN ('DEPARTMENT_MANAGER', 'MANAGER'));

                DELETE FROM ""Roles""
                WHERE ""Code"" IN ('DEPARTMENT_MANAGER', 'MANAGER');
            ");

            // 2. Bổ sung các Permission còn thiếu (Task, Position, Report, AuditLog)
            migrationBuilder.Sql(@"
                -- Task Permissions
                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'TASK.VIEW', 'TASK', 'VIEW', 'View Tasks', 'Xem danh sách công việc', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'TASK.VIEW');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'TASK.UPDATE', 'TASK', 'UPDATE', 'Update Task', 'Cập nhật công việc', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'TASK.UPDATE');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'TASK.DELETE', 'TASK', 'DELETE', 'Delete Task', 'Xóa công việc', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'TASK.DELETE');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'TASK.MOVE', 'TASK', 'MOVE', 'Move Task', 'Di chuyển trạng thái công việc', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'TASK.MOVE');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'TASK.ASSIGN', 'TASK', 'ASSIGN', 'Assign Task', 'Phân công công việc', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'TASK.ASSIGN');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'TASK.COMMENT', 'TASK', 'COMMENT', 'Comment Task', 'Bình luận công việc', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'TASK.COMMENT');

                -- Position Permissions
                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'POSITION.VIEW', 'POSITION', 'VIEW', 'View Positions', 'Xem danh sách chức vụ', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'POSITION.VIEW');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'POSITION.CREATE', 'POSITION', 'CREATE', 'Create Position', 'Tạo chức vụ', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'POSITION.CREATE');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'POSITION.UPDATE', 'POSITION', 'UPDATE', 'Update Position', 'Cập nhật chức vụ', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'POSITION.UPDATE');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'POSITION.DELETE', 'POSITION', 'DELETE', 'Delete Position', 'Xóa chức vụ', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'POSITION.DELETE');

                -- Report Permissions
                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'REPORT.VIEW', 'REPORT', 'VIEW', 'View Reports', 'Xem báo cáo hệ thống', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'REPORT.VIEW');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'REPORT.EXPORT', 'REPORT', 'EXPORT', 'Export Reports', 'Xuất báo cáo hệ thống', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'REPORT.EXPORT');

                -- Audit Log Permissions
                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'AUDIT_LOG.VIEW', 'AUDIT_LOG', 'VIEW', 'View Audit Logs', 'Xem nhật ký kiểm toán', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'AUDIT_LOG.VIEW');
            ");

            // 3. Khóa chặt: Tước quyền ROLE.* và PERMISSION.* khỏi ADMINS (Chỉ SUPER_ADMIN độc quyền quản lý Role/Permission)
            migrationBuilder.Sql(@"
                DELETE FROM ""RolePermissions""
                WHERE ""RoleId"" = (SELECT ""Id"" FROM ""Roles"" WHERE ""Code"" = 'ADMINS')
                  AND ""PermissionId"" IN (
                      SELECT ""Id"" FROM ""Permissions"" 
                      WHERE ""Code"" LIKE 'ROLE.%' OR ""Code"" LIKE 'PERMISSION.%'
                  );
            ");

            // 4. Gán quyền vận hành doanh nghiệp cho ADMINS
            migrationBuilder.Sql(@"
                INSERT INTO ""RolePermissions"" (""Id"", ""RoleId"", ""PermissionId"", ""AssignedAt"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), r.""Id"", p.""Id"", NOW(), NOW(), false
                FROM ""Roles"" r
                CROSS JOIN ""Permissions"" p
                WHERE r.""Code"" = 'ADMINS'
                  AND (
                      p.""Code"" LIKE 'DEPARTMENT.%' OR
                      p.""Code"" LIKE 'DEPARTMENT_MEMBER.%' OR
                      p.""Code"" LIKE 'POSITION.%' OR
                      p.""Code"" LIKE 'EMPLOYEE.%' OR
                      p.""Code"" LIKE 'PROJECT.%' OR
                      p.""Code"" LIKE 'PROJECT_MEMBER.%' OR
                      p.""Code"" LIKE 'TASK.%' OR
                      p.""Code"" LIKE 'REPORT.%' OR
                      p.""Code"" LIKE 'AUDIT_LOG.%' OR
                      p.""Code"" LIKE 'USER.%'
                  )
                  AND NOT EXISTS (
                      SELECT 1 FROM ""RolePermissions"" rp
                      WHERE rp.""RoleId"" = r.""Id"" AND rp.""PermissionId"" = p.""Id""
                  );
            ");

            // 5. Gán toàn bộ quyền mới cho SUPER_ADMIN
            migrationBuilder.Sql(@"
                INSERT INTO ""RolePermissions"" (""Id"", ""RoleId"", ""PermissionId"", ""AssignedAt"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), r.""Id"", p.""Id"", NOW(), NOW(), false
                FROM ""Roles"" r
                CROSS JOIN ""Permissions"" p
                WHERE r.""Code"" = 'SUPER_ADMIN'
                  AND NOT EXISTS (
                      SELECT 1 FROM ""RolePermissions"" rp
                      WHERE rp.""RoleId"" = r.""Id"" AND rp.""PermissionId"" = p.""Id""
                  );
            ");

            // 6. Chuẩn hóa quyền cho EMPLOYEE: chỉ giữ quyền xem cơ bản cá nhân
            migrationBuilder.Sql(@"
                DELETE FROM ""RolePermissions""
                WHERE ""RoleId"" = (SELECT ""Id"" FROM ""Roles"" WHERE ""Code"" = 'EMPLOYEE')
                  AND ""PermissionId"" NOT IN (
                      SELECT ""Id"" FROM ""Permissions""
                      WHERE ""Code"" IN (
                          'USER.VIEW_DETAIL', 
                          'USER.CHANGE_PASSWORD', 
                          'USER.CHANGE_AVATAR', 
                          'DEPARTMENT.VIEW', 
                          'PROJECT.VIEW', 
                          'TASK.VIEW',
                          'TASK.CREATE'
                      )
                  );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
