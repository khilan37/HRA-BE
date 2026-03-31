using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRA.Infrastructure.src.HRA.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChatbotLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "chatbot");

            migrationBuilder.CreateTable(
                name: "ChatbotLogs",
                schema: "chatbot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    UserRole = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MessageIn = table.Column<string>(type: "text", nullable: false),
                    MessageOut = table.Column<string>(type: "text", nullable: false),
                    TopicClassified = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    WasBlocked = table.Column<bool>(type: "boolean", nullable: false),
                    BlockReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    GeminiTokensUsed = table.Column<int>(type: "integer", nullable: false),
                    ResponseTimeMs = table.Column<int>(type: "integer", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatbotLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatbotLogs_Timestamp",
                schema: "chatbot",
                table: "ChatbotLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_ChatbotLogs_UserId",
                schema: "chatbot",
                table: "ChatbotLogs",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChatbotLogs",
                schema: "chatbot");
        }
    }
}
