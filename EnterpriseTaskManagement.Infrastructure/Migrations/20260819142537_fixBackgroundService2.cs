using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class fixBackgroundService2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Token",
                table: "EmailVerifications",
                newName: "Code");

            migrationBuilder.RenameIndex(
                name: "IX_EmailVerifications_Token",
                table: "EmailVerifications",
                newName: "IX_EmailVerifications_Code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Code",
                table: "EmailVerifications",
                newName: "Token");

            migrationBuilder.RenameIndex(
                name: "IX_EmailVerifications_Code",
                table: "EmailVerifications",
                newName: "IX_EmailVerifications_Token");
        }
    }
}
