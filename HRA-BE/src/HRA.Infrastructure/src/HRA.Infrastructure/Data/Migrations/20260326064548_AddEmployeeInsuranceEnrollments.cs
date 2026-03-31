using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRA.Infrastructure.src.HRA.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeInsuranceEnrollments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeInsuranceEnrollments",
                schema: "hra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    MarketplacePlanId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CarrierName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PlanName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    MetalLevel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MonthlyPremium = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    HouseholdSize = table.Column<int>(type: "integer", nullable: false),
                    HouseholdIncome = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    CoverageStartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CoverageEndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AttestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProofDocumentUrl = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ProofFileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeInsuranceEnrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeInsuranceEnrollments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "hra",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeInsuranceEnrollments_EmployeeId",
                schema: "hra",
                table: "EmployeeInsuranceEnrollments",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeInsuranceEnrollments_EmployeeId_Status",
                schema: "hra",
                table: "EmployeeInsuranceEnrollments",
                columns: new[] { "EmployeeId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeInsuranceEnrollments",
                schema: "hra");
        }
    }
}
