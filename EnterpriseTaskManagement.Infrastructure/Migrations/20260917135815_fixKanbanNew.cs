using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class fixKanbanNew : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaskItems_KanbanColumns_KanbanColumnId",
                table: "TaskItems");

            migrationBuilder.DropIndex(
                name: "IX_TaskItems_KanbanColumnId",
                table: "TaskItems");

            migrationBuilder.DropColumn(
                name: "KanbanColumnId",
                table: "TaskItems");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "KanbanColumnId",
                table: "TaskItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskItems_KanbanColumnId",
                table: "TaskItems",
                column: "KanbanColumnId");

            migrationBuilder.AddForeignKey(
                name: "FK_TaskItems_KanbanColumns_KanbanColumnId",
                table: "TaskItems",
                column: "KanbanColumnId",
                principalTable: "KanbanColumns",
                principalColumn: "Id");
        }
    }
}
