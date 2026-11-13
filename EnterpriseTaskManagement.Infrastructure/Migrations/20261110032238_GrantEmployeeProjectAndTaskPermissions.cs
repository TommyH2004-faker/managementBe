using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class GrantEmployeeProjectAndTaskPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                INSERT INTO ""RolePermissions"" (""Id"", ""RoleId"", ""PermissionId"", ""AssignedAt"", ""CreatedAt"", ""IsDeleted"")
                SELECT gen_random_uuid(), r.""Id"", p.""Id"", NOW(), NOW(), false
                FROM ""Roles"" r
                CROSS JOIN ""Permissions"" p
                WHERE r.""Code"" = 'EMPLOYEE'
                  AND p.""Code"" IN (
                      'USER.VIEW_DETAIL',
                      'USER.CHANGE_AVATAR',
                      'AUTH.CHANGE_PASSWORD',
                      'AUTH.VIEW_ACTIVE_SESSION',
                      'AUTH.REVOKE_SESSION',
                      'DEPARTMENT.VIEW',
                      'DEPARTMENT.VIEW_DETAIL',
                      'DEPARTMENT_MEMBER.VIEW',
                      'EMPLOYEE.VIEW',
                      'EMPLOYEE.VIEW_DETAIL',
                      'PROJECT.VIEW',
                      'PROJECT.VIEW_DETAIL',
                      'PROJECT.VIEW_STATISTIC',
                      'PROJECT_MEMBER.VIEW',
                      'TASK.VIEW',
                      'TASK.CREATE',
                      'TASK.UPDATE',
                      'TASK.MOVE',
                      'TASK.ASSIGN',
                      'TASK.COMMENT',
                      'CHAT.VIEW',
                      'CHAT.CREATE_GROUP'
                  )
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
                WHERE ""RoleId"" = (SELECT ""Id"" FROM ""Roles"" WHERE ""Code"" = 'EMPLOYEE')
                  AND ""PermissionId"" IN (
                      SELECT ""Id"" FROM ""Permissions""
                      WHERE ""Code"" IN (
                          'PROJECT.VIEW_DETAIL',
                          'PROJECT.VIEW_STATISTIC',
                          'PROJECT_MEMBER.VIEW',
                          'DEPARTMENT_MEMBER.VIEW',
                          'EMPLOYEE.VIEW',
                          'EMPLOYEE.VIEW_DETAIL',
                          'TASK.UPDATE',
                          'TASK.MOVE',
                          'TASK.ASSIGN',
                          'TASK.COMMENT'
                      )
                  );
            ");
        }
    }
}
