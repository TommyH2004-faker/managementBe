using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class fixForeiginKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaskLabels_TaskId_LabelId",
                table: "TaskLabels");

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
                name: "IX_TaskLabels_TaskId_LabelId",
                table: "TaskLabels",
                columns: new[] { "TaskId", "LabelId" },
                unique: true,
                filter: "\"IsActive\" = true");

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
                name: "FK_TaskItems_TaskItems_ParentTaskId",
                table: "TaskItems",
                column: "ParentTaskId",
                principalTable: "TaskItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TaskLabels_TaskItems_TaskItemId",
                table: "TaskLabels",
                column: "TaskItemId",
                principalTable: "TaskItems",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskAssignments_TaskItems_TaskItemId",
                table: "TaskAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskItems_TaskItems_ParentTaskId",
                table: "TaskItems");

            migrationBuilder.DropForeignKey(
                name: "FK_TaskLabels_TaskItems_TaskItemId",
                table: "TaskLabels");

            migrationBuilder.DropIndex(
                name: "IX_TaskLabels_TaskId_LabelId",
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

            migrationBuilder.CreateIndex(
                name: "IX_TaskLabels_TaskId_LabelId",
                table: "TaskLabels",
                columns: new[] { "TaskId", "LabelId" },
                unique: true);
        }
    }
}
