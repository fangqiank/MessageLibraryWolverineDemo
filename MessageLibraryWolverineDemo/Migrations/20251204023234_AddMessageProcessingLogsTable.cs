using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MessageLibraryWolverineDemo.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageProcessingLogsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MessageProcessingLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MessageType = table.Column<string>(type: "text", nullable: false),
                    MessageId = table.Column<string>(type: "text", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsSuccess = table.Column<bool>(type: "boolean", nullable: false),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    ProcessingTimeMs = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    OrderId = table.Column<string>(type: "text", nullable: true),
                    WorkerId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MessageProcessingLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MessageProcessingLogs_IsSuccess",
                table: "MessageProcessingLogs",
                column: "IsSuccess");

            migrationBuilder.CreateIndex(
                name: "IX_MessageProcessingLogs_MessageType",
                table: "MessageProcessingLogs",
                column: "MessageType");

            migrationBuilder.CreateIndex(
                name: "IX_MessageProcessingLogs_StartedAt",
                table: "MessageProcessingLogs",
                column: "StartedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MessageProcessingLogs");
        }
    }
}
