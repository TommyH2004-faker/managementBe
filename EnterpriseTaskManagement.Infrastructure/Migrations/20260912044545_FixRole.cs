using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Roles_IsSystem",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Roles_Priority",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Roles_RoleType",
                table: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Roles_RoleType_Priority",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "IsSystem",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "RoleType",
                table: "Roles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSystem",
                table: "Roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Priority",
                table: "Roles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RoleType",
                table: "Roles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_IsSystem",
                table: "Roles",
                column: "IsSystem");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Priority",
                table: "Roles",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_RoleType",
                table: "Roles",
                column: "RoleType");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_RoleType_Priority",
                table: "Roles",
                columns: new[] { "RoleType", "Priority" });
        }
    }
}
