using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisorFtth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketClosureReportAndPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MaterialsUsedJson",
                table: "SupportTickets",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkOutcome",
                table: "SupportTickets",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TicketPhotos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TicketId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    RelativePath = table.Column<string>(type: "text", nullable: false),
                    ContentType = table.Column<string>(type: "text", nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true),
                    UploadedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketPhotos", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TicketPhotos_TenantId_TicketId_CreatedUtc",
                table: "TicketPhotos",
                columns: new[] { "TenantId", "TicketId", "CreatedUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TicketPhotos");

            migrationBuilder.DropColumn(
                name: "MaterialsUsedJson",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "WorkOutcome",
                table: "SupportTickets");
        }
    }
}
