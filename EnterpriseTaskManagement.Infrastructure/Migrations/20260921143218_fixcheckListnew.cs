using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class fixcheckListnew : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Checklists_TaskItems_TaskId1",
                table: "Checklists");

            migrationBuilder.DropIndex(
                name: "IX_Checklists_TaskId1",
                table: "Checklists");

            migrationBuilder.DropColumn(
                name: "TaskId1",
                table: "Checklists");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TaskId1",
                table: "Checklists",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Checklists_TaskId1",
                table: "Checklists",
                column: "TaskId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Checklists_TaskItems_TaskId1",
                table: "Checklists",
                column: "TaskId1",
                principalTable: "TaskItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
