using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectMemberRemovedAuditFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RemovedAt",
                table: "ProjectMembers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RemovedByUserId",
                table: "ProjectMembers",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "ProjectMembers"
                SET "RemovedAt" = "LeftDate"
                WHERE "RemovedAt" IS NULL AND "LeftDate" IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RemovedAt",
                table: "ProjectMembers");

            migrationBuilder.DropColumn(
                name: "RemovedByUserId",
                table: "ProjectMembers");
        }
    }
}
