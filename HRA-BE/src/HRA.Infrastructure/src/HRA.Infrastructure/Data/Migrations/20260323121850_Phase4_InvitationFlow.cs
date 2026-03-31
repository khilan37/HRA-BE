using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRA.Infrastructure.src.HRA.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase4_InvitationFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "InvitationId",
                schema: "auth",
                table: "Users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Department",
                schema: "hra",
                table: "Employees",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "EmploymentType",
                schema: "hra",
                table: "Employees",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "InvitationId",
                schema: "hra",
                table: "Employees",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvitedBy",
                schema: "hra",
                table: "Employees",
                type: "character varying(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "JobTitle",
                schema: "hra",
                table: "Employees",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "OnboardedAt",
                schema: "hra",
                table: "Employees",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalEmail",
                schema: "hra",
                table: "Employees",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "hra",
                table: "Employees",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "WorkEmail",
                schema: "hra",
                table: "Employees",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "WorkStartDate",
                schema: "hra",
                table: "Employees",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Invitations",
                schema: "hra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployerId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvitedByUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    EmployeeName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EmployeeEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Department = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EmploymentType = table.Column<int>(type: "integer", nullable: false),
                    JobTitle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HraPlanTier = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Token = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TokenExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResentCount = table.Column<int>(type: "integer", nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Invitations_Employers_EmployerId",
                        column: x => x.EmployerId,
                        principalSchema: "hra",
                        principalTable: "Employers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Employees_InvitationId",
                schema: "hra",
                table: "Employees",
                column: "InvitationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employees_WorkEmail",
                schema: "hra",
                table: "Employees",
                column: "WorkEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Invitations_EmployeeEmail_Status",
                schema: "hra",
                table: "Invitations",
                columns: new[] { "EmployeeEmail", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Invitations_EmployerId_Status",
                schema: "hra",
                table: "Invitations",
                columns: new[] { "EmployerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Invitations_Token",
                schema: "hra",
                table: "Invitations",
                column: "Token",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Employees_Invitations_InvitationId",
                schema: "hra",
                table: "Employees",
                column: "InvitationId",
                principalSchema: "hra",
                principalTable: "Invitations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Employees_Invitations_InvitationId",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropTable(
                name: "Invitations",
                schema: "hra");

            migrationBuilder.DropIndex(
                name: "IX_Employees_InvitationId",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropIndex(
                name: "IX_Employees_WorkEmail",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "InvitationId",
                schema: "auth",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Department",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "EmploymentType",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "InvitationId",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "InvitedBy",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "JobTitle",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "OnboardedAt",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "PersonalEmail",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "WorkEmail",
                schema: "hra",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "WorkStartDate",
                schema: "hra",
                table: "Employees");
        }
    }
}
