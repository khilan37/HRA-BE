using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRA.Infrastructure.src.HRA.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOcrResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OcrResults",
                schema: "claims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimId = table.Column<Guid>(type: "uuid", nullable: true),
                    EngineUsed = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ExtractedProvider = table.Column<string>(type: "text", nullable: true),
                    ExtractedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExtractedAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    ExtractedService = table.Column<string>(type: "text", nullable: true),
                    ExtractedLineItems = table.Column<string>(type: "jsonb", nullable: true),
                    OverallConfidence = table.Column<float>(type: "real", nullable: false),
                    FieldConfidences = table.Column<string>(type: "jsonb", nullable: true),
                    RawResponse = table.Column<string>(type: "text", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OcrResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OcrResults_Claims_ClaimId",
                        column: x => x.ClaimId,
                        principalSchema: "claims",
                        principalTable: "Claims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OcrResults_ClaimId",
                schema: "claims",
                table: "OcrResults",
                column: "ClaimId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OcrResults",
                schema: "claims");
        }
    }
}
