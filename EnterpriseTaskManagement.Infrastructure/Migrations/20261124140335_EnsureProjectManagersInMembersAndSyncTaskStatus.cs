using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnsureProjectManagersInMembersAndSyncTaskStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Kích hoạt lại và gán vai trò ProjectManager (1) nếu PM đã từng nằm trong ProjectMembers
            migrationBuilder.Sql(@"
                UPDATE ""ProjectMembers"" pm
                SET ""IsActive"" = true,
                    ""LeftDate"" = NULL,
                    ""Role"" = 1
                FROM ""Projects"" pr
                WHERE pm.""ProjectId"" = pr.""Id""
                  AND pm.""EmployeeId"" = pr.""ManagerId""
                  AND NOT pr.""IsDeleted""
                  AND (pm.""IsActive"" = false OR pm.""Role"" <> 1);
            ");

            // 2. Bổ sung ProjectMembers cho các dự án hiện có mà ManagerId chưa nằm trong bảng ProjectMembers
            migrationBuilder.Sql(@"
                INSERT INTO ""ProjectMembers"" (""Id"", ""ProjectId"", ""EmployeeId"", ""Role"", ""JoinedDate"", ""LeftDate"", ""IsActive"")
                SELECT gen_random_uuid(), pr.""Id"", pr.""ManagerId"", 1, NOW(), NULL, true
                FROM ""Projects"" pr
                INNER JOIN ""Users"" u ON u.""Id"" = pr.""ManagerId""
                WHERE NOT pr.""IsDeleted""
                  AND pr.""ManagerId"" <> '00000000-0000-0000-0000-000000000000'
                  AND NOT EXISTS (
                      SELECT 1 FROM ""ProjectMembers"" pm
                      WHERE pm.""ProjectId"" = pr.""Id"" AND pm.""EmployeeId"" = pr.""ManagerId""
                  );
            ");

            // 3. Đồng bộ TaskItems.Status theo KanbanColumns.ColumnType nếu phát hiện lệch
            migrationBuilder.Sql(@"
                UPDATE ""TaskItems"" t
                SET ""Status"" = CASE c.""ColumnType""
                    WHEN 'Todo' THEN 1
                    WHEN 'InProgress' THEN 2
                    WHEN 'Review' THEN 3
                    WHEN 'Done' THEN 4
                    ELSE t.""Status""
                END
                FROM ""KanbanColumns"" c
                WHERE t.""ColumnId"" = c.""Id""
                  AND NOT t.""IsDeleted""
                  AND (
                      (c.""ColumnType"" = 'Todo' AND t.""Status"" <> 1) OR
                      (c.""ColumnType"" = 'InProgress' AND t.""Status"" <> 2) OR
                      (c.""ColumnType"" = 'Review' AND t.""Status"" <> 3) OR
                      (c.""ColumnType"" = 'Done' AND t.""Status"" <> 4)
                  );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data-fix migration: không xóa dữ liệu thành viên hay đảo ngược trạng thái hợp lệ khi rollback.
        }
    }
}
