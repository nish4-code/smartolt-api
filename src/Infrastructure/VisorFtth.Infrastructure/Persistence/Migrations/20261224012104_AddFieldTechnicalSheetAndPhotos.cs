using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisorFtth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFieldTechnicalSheetAndPhotos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EnclosureType",
                table: "NapBoxes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FreePassThroughStrands",
                table: "NapBoxes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PassThroughNote",
                table: "NapBoxes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhysicalCapacityStatus",
                table: "NapBoxes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "FiberStrands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FiberRouteId = table.Column<Guid>(type: "uuid", nullable: false),
                    StrandNumber = table.Column<int>(type: "integer", nullable: false),
                    BufferTubeNumber = table.Column<int>(type: "integer", nullable: false),
                    ColorName = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    UsedByNote = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiberStrands", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FieldPhotos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NapBoxId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_FieldPhotos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NapInternalSplitters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NapBoxId = table.Column<Guid>(type: "uuid", nullable: false),
                    SplitterType = table.Column<string>(type: "text", nullable: false),
                    OutputCount = table.Column<int>(type: "integer", nullable: false),
                    TrunkFiberConnection = table.Column<string>(type: "text", nullable: true),
                    Note = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NapInternalSplitters", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FiberStrands_TenantId_FiberRouteId_StrandNumber",
                table: "FiberStrands",
                columns: new[] { "TenantId", "FiberRouteId", "StrandNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FieldPhotos_TenantId_NapBoxId_CreatedUtc",
                table: "FieldPhotos",
                columns: new[] { "TenantId", "NapBoxId", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_NapInternalSplitters_TenantId_NapBoxId",
                table: "NapInternalSplitters",
                columns: new[] { "TenantId", "NapBoxId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FiberStrands");

            migrationBuilder.DropTable(
                name: "FieldPhotos");

            migrationBuilder.DropTable(
                name: "NapInternalSplitters");

            migrationBuilder.DropColumn(
                name: "EnclosureType",
                table: "NapBoxes");

            migrationBuilder.DropColumn(
                name: "FreePassThroughStrands",
                table: "NapBoxes");

            migrationBuilder.DropColumn(
                name: "PassThroughNote",
                table: "NapBoxes");

            migrationBuilder.DropColumn(
                name: "PhysicalCapacityStatus",
                table: "NapBoxes");
        }
    }
}
