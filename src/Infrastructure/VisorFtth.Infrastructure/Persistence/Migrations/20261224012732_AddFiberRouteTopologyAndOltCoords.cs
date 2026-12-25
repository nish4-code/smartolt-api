using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisorFtth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFiberRouteTopologyAndOltCoords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Olts",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Olts",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginNodeId",
                table: "FiberRoutes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OriginNodeType",
                table: "FiberRoutes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ParentCableReference",
                table: "FiberRoutes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TargetNodeId",
                table: "FiberRoutes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TargetNodeType",
                table: "FiberRoutes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UsedStrandCount",
                table: "FiberRoutes",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Olts");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Olts");

            migrationBuilder.DropColumn(
                name: "OriginNodeId",
                table: "FiberRoutes");

            migrationBuilder.DropColumn(
                name: "OriginNodeType",
                table: "FiberRoutes");

            migrationBuilder.DropColumn(
                name: "ParentCableReference",
                table: "FiberRoutes");

            migrationBuilder.DropColumn(
                name: "TargetNodeId",
                table: "FiberRoutes");

            migrationBuilder.DropColumn(
                name: "TargetNodeType",
                table: "FiberRoutes");

            migrationBuilder.DropColumn(
                name: "UsedStrandCount",
                table: "FiberRoutes");
        }
    }
}
