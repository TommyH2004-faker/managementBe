using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedChatAndMissingPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Bổ sung các Permission còn thiếu cho Chat, Role và Department
            migrationBuilder.Sql(@"
                -- Chat Permissions
                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'CHAT.VIEW', 'CHAT', 'VIEW', 'View Chat', 'Xem tin nhắn và cuộc trò chuyện', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'CHAT.VIEW');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'CHAT.CREATE_GROUP', 'CHAT', 'CREATE_GROUP', 'Create Chat Group', 'Tạo nhóm trò chuyện', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'CHAT.CREATE_GROUP');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'CHAT.CREATE_DEPARTMENT_GROUP', 'CHAT', 'CREATE_DEPARTMENT_GROUP', 'Create Department Chat Group', 'Tạo nhóm trò chuyện phòng ban', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'CHAT.CREATE_DEPARTMENT_GROUP');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'CHAT.ADD_CROSS_DEPARTMENT_MEMBERS', 'CHAT', 'ADD_CROSS_DEPARTMENT_MEMBERS', 'Add Cross-Department Members', 'Thêm thành viên phòng ban khác vào nhóm', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'CHAT.ADD_CROSS_DEPARTMENT_MEMBERS');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'CHAT.MANAGE_CONVERSATIONS', 'CHAT', 'MANAGE_CONVERSATIONS', 'Manage Conversations', 'Quản lý cuộc trò chuyện (lưu trữ, ghim, cấu hình)', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'CHAT.MANAGE_CONVERSATIONS');

                -- Missing Role & Department Permissions
                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'ROLE.ASSIGN_TO_USER', 'ROLE', 'ASSIGN_TO_USER', 'Assign Role To User', 'Gán quyền hệ thống cho người dùng', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'ROLE.ASSIGN_TO_USER');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'ROLE.REMOVE_FROM_USER', 'ROLE', 'REMOVE_FROM_USER', 'Remove Role From User', 'Gỡ quyền hệ thống khỏi người dùng', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'ROLE.REMOVE_FROM_USER');

                INSERT INTO ""Permissions"" (""Id"", ""Code"", ""Module"", ""Action"", ""DisplayName"", ""Description"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), 'DEPARTMENT.TRANSFER_MEMBER', 'DEPARTMENT', 'TRANSFER_MEMBER', 'Transfer Member', 'Điều chuyển thành viên giữa các phòng ban', NOW(), false
                WHERE NOT EXISTS (SELECT 1 FROM ""Permissions"" WHERE ""Code"" = 'DEPARTMENT.TRANSFER_MEMBER');
            ");

            // 2. Gán toàn bộ quyền mới cho SUPER_ADMIN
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

            // 3. Gán quyền CHAT.* và DEPARTMENT.TRANSFER_MEMBER cho ADMINS
            migrationBuilder.Sql(@"
                INSERT INTO ""RolePermissions"" (""Id"", ""RoleId"", ""PermissionId"", ""AssignedAt"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), r.""Id"", p.""Id"", NOW(), NOW(), false
                FROM ""Roles"" r
                CROSS JOIN ""Permissions"" p
                WHERE r.""Code"" = 'ADMINS'
                  AND (
                      p.""Code"" LIKE 'CHAT.%' OR
                      p.""Code"" = 'DEPARTMENT.TRANSFER_MEMBER'
                  )
                  AND NOT EXISTS (
                      SELECT 1 FROM ""RolePermissions"" rp
                      WHERE rp.""RoleId"" = r.""Id"" AND rp.""PermissionId"" = p.""Id""
                  );
            ");

            // 4. Gán quyền CHAT.VIEW và CHAT.CREATE_GROUP cho EMPLOYEE
            migrationBuilder.Sql(@"
                INSERT INTO ""RolePermissions"" (""Id"", ""RoleId"", ""PermissionId"", ""AssignedAt"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), r.""Id"", p.""Id"", NOW(), NOW(), false
                FROM ""Roles"" r
                CROSS JOIN ""Permissions"" p
                WHERE r.""Code"" = 'EMPLOYEE'
                  AND p.""Code"" IN ('CHAT.VIEW', 'CHAT.CREATE_GROUP')
                  AND NOT EXISTS (
                      SELECT 1 FROM ""RolePermissions"" rp
                      WHERE rp.""RoleId"" = r.""Id"" AND rp.""PermissionId"" = p.""Id""
                  );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}

