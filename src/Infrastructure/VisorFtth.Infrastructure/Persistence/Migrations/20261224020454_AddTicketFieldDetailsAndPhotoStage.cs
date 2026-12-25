using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisorFtth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketFieldDetailsAndPhotoStage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Stage",
                table: "TicketPhotos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "SupportTickets",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "SupportTickets",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerPhone",
                table: "SupportTickets",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FinalRxSignalDbm",
                table: "SupportTickets",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduledVisitUtc",
                table: "SupportTickets",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Stage",
                table: "TicketPhotos");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "CustomerPhone",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "FinalRxSignalDbm",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "ScheduledVisitUtc",
                table: "SupportTickets");
        }
    }
}
