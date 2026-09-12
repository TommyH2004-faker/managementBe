using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixSessionTokenColumnType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PostgreSQL requires USING clause to cast varchar -> uuid
            // Drop the unique index first, then alter, then recreate
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS \"IX_UserSessions_SessionToken\";");

            migrationBuilder.Sql(
                "ALTER TABLE \"UserSessions\" ALTER COLUMN \"SessionToken\" TYPE uuid USING \"SessionToken\"::uuid;");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"IX_UserSessions_SessionToken\" ON \"UserSessions\" (\"SessionToken\");");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "SessionToken",
                table: "UserSessions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }
    }
}
