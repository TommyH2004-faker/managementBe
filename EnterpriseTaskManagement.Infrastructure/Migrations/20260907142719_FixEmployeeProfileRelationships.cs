using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixEmployeeProfileRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeProfiles_Departments_DepartmentId1",
                table: "EmployeeProfiles");

            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeProfiles_Positions_PositionId1",
                table: "EmployeeProfiles");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeProfiles_DepartmentId1",
                table: "EmployeeProfiles");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeProfiles_PositionId1",
                table: "EmployeeProfiles");

            migrationBuilder.DropColumn(
                name: "DepartmentId1",
                table: "EmployeeProfiles");

            migrationBuilder.DropColumn(
                name: "PositionId1",
                table: "EmployeeProfiles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId1",
                table: "EmployeeProfiles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "PositionId1",
                table: "EmployeeProfiles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeProfiles_DepartmentId1",
                table: "EmployeeProfiles",
                column: "DepartmentId1");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeProfiles_PositionId1",
                table: "EmployeeProfiles",
                column: "PositionId1");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeProfiles_Departments_DepartmentId1",
                table: "EmployeeProfiles",
                column: "DepartmentId1",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeProfiles_Positions_PositionId1",
                table: "EmployeeProfiles",
                column: "PositionId1",
                principalTable: "Positions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
