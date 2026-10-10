using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NotificationRecipientUseUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "EmployeeId",
                table: "NotificationRecipients",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_NotificationRecipients_NotificationId_EmployeeId",
                table: "NotificationRecipients",
                newName: "IX_NotificationRecipients_NotificationId_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_NotificationRecipients_EmployeeId",
                table: "NotificationRecipients",
                newName: "IX_NotificationRecipients_UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "NotificationRecipients",
                newName: "EmployeeId");

            migrationBuilder.RenameIndex(
                name: "IX_NotificationRecipients_UserId",
                table: "NotificationRecipients",
                newName: "IX_NotificationRecipients_EmployeeId");

            migrationBuilder.RenameIndex(
                name: "IX_NotificationRecipients_NotificationId_UserId",
                table: "NotificationRecipients",
                newName: "IX_NotificationRecipients_NotificationId_EmployeeId");
        }
    }
}
