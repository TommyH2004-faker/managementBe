using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixTaskAssignmentAndLabelForeignKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskAssignments_TaskItems_TaskItemId",
                table: "TaskAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskLabels_TaskItems_TaskItemId",
                table: "TaskLabels");

            migrationBuilder.DropIndex(
                name: "IX_TaskLabels_TaskItemId",
                table: "TaskLabels");

            migrationBuilder.DropIndex(
                name: "IX_TaskAssignments_TaskItemId",
                table: "TaskAssignments");

            migrationBuilder.DropColumn(
                name: "TaskItemId",
                table: "TaskLabels");

            migrationBuilder.DropColumn(
                name: "TaskItemId",
                table: "TaskAssignments");

            // Dọn các bản ghi mồ côi (nếu có do xóa cứng TaskItems trước đây) trước khi gắn khóa ngoại chuẩn
            migrationBuilder.Sql("""
                DELETE FROM "TaskAssignments" ta
                WHERE NOT EXISTS (SELECT 1 FROM "TaskItems" ti WHERE ti."Id" = ta."TaskId");
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskAssignments_TaskItems_TaskId",
                table: "TaskAssignments",
                column: "TaskId",
                principalTable: "TaskItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskAssignments_TaskItems_TaskId",
                table: "TaskAssignments");

            migrationBuilder.AddColumn<Guid>(
                name: "TaskItemId",
                table: "TaskLabels",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TaskItemId",
                table: "TaskAssignments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskLabels_TaskItemId",
                table: "TaskLabels",
                column: "TaskItemId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskAssignments_TaskItemId",
                table: "TaskAssignments",
                column: "TaskItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskAssignments_TaskItems_TaskItemId",
                table: "TaskAssignments",
                column: "TaskItemId",
                principalTable: "TaskItems",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskLabels_TaskItems_TaskItemId",
                table: "TaskLabels",
                column: "TaskItemId",
                principalTable: "TaskItems",
                principalColumn: "Id");
        }
    }
}
