using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisorFtth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialFtthSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CableReserves",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "text", nullable: false),
                    LengthMeters = table.Column<int>(type: "integer", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true),
                    RecordedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CableReserves", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CoverageQueryLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    RadiusMeters = table.Column<double>(type: "double precision", nullable: false),
                    HasCoverage = table.Column<bool>(type: "boolean", nullable: false),
                    RecommendedNapId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecommendedNapName = table.Column<string>(type: "text", nullable: true),
                    NearestDistanceMeters = table.Column<double>(type: "double precision", nullable: true),
                    QueriedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoverageQueryLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DistributionCabinets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SmartOltCabinetId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Address = table.Column<string>(type: "text", nullable: true),
                    Note = table.Column<string>(type: "text", nullable: true),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DistributionCabinets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FiberRoutes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    StrandCount = table.Column<int>(type: "integer", nullable: false),
                    RouteType = table.Column<string>(type: "text", nullable: false),
                    CoordinatesJson = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FiberRoutes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MassOutageAlerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Scope = table.Column<string>(type: "text", nullable: false),
                    ReferenceId = table.Column<string>(type: "text", nullable: false),
                    ReferenceName = table.Column<string>(type: "text", nullable: false),
                    Cause = table.Column<int>(type: "integer", nullable: false),
                    AffectedOnus = table.Column<int>(type: "integer", nullable: false),
                    TotalOnus = table.Column<int>(type: "integer", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TelegramNotified = table.Column<bool>(type: "boolean", nullable: false),
                    DetectedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MassOutageAlerts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NapBoxes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SmartOltOdbId = table.Column<string>(type: "text", nullable: false),
                    ExternalId = table.Column<string>(type: "text", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    ZoneId = table.Column<string>(type: "text", nullable: false),
                    ZoneName = table.Column<string>(type: "text", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    PortCapacity = table.Column<int>(type: "integer", nullable: false),
                    FieldNote = table.Column<string>(type: "text", nullable: true),
                    UpdatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NapBoxes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Olts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SmartOltId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    HardwareVersion = table.Column<string>(type: "text", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: false),
                    SubscriptionExpired = table.Column<bool>(type: "boolean", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Olts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Onus",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UniqueExternalId = table.Column<string>(type: "text", nullable: false),
                    SerialNumber = table.Column<string>(type: "text", nullable: false),
                    CustomerName = table.Column<string>(type: "text", nullable: false),
                    Address = table.Column<string>(type: "text", nullable: true),
                    SmartOltOltId = table.Column<string>(type: "text", nullable: false),
                    OltName = table.Column<string>(type: "text", nullable: false),
                    Board = table.Column<string>(type: "text", nullable: false),
                    Port = table.Column<string>(type: "text", nullable: false),
                    OnuIndex = table.Column<string>(type: "text", nullable: false),
                    SmartOltOdbId = table.Column<string>(type: "text", nullable: true),
                    OdbName = table.Column<string>(type: "text", nullable: true),
                    OdbPort = table.Column<int>(type: "integer", nullable: true),
                    SealNumber = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    SignalQuality = table.Column<int>(type: "integer", nullable: false),
                    Signal1310Dbm = table.Column<double>(type: "double precision", nullable: true),
                    Signal1490Dbm = table.Column<double>(type: "double precision", nullable: true),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    LastStatusChangeUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Onus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OnuSignalHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OnuId = table.Column<Guid>(type: "uuid", nullable: false),
                    Signal1310Dbm = table.Column<double>(type: "double precision", nullable: true),
                    Signal1490Dbm = table.Column<double>(type: "double precision", nullable: true),
                    RecordedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OnuSignalHistories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TenantIntegrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SmartOltBaseUrl = table.Column<string>(type: "text", nullable: false),
                    EncryptedSmartOltApiKey = table.Column<string>(type: "text", nullable: false),
                    EncryptedTelegramBotToken = table.Column<string>(type: "text", nullable: true),
                    TelegramChatId = table.Column<string>(type: "text", nullable: true),
                    WebhookUrl = table.Column<string>(type: "text", nullable: true),
                    UseLocalMock = table.Column<bool>(type: "boolean", nullable: false),
                    LastSyncUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantIntegrations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Subdomain = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    DefaultNapPortCapacity = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    FullName = table.Column<string>(type: "text", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CableReserves_TenantId",
                table: "CableReserves",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CoverageQueryLogs_TenantId_HasCoverage_QueriedUtc",
                table: "CoverageQueryLogs",
                columns: new[] { "TenantId", "HasCoverage", "QueriedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DistributionCabinets_TenantId_SmartOltCabinetId",
                table: "DistributionCabinets",
                columns: new[] { "TenantId", "SmartOltCabinetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FiberRoutes_TenantId",
                table: "FiberRoutes",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MassOutageAlerts_TenantId_IsActive",
                table: "MassOutageAlerts",
                columns: new[] { "TenantId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_MassOutageAlerts_TenantId_Scope_ReferenceId_IsActive",
                table: "MassOutageAlerts",
                columns: new[] { "TenantId", "Scope", "ReferenceId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_NapBoxes_TenantId_SmartOltOdbId",
                table: "NapBoxes",
                columns: new[] { "TenantId", "SmartOltOdbId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Olts_TenantId_SmartOltId",
                table: "Olts",
                columns: new[] { "TenantId", "SmartOltId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Onus_TenantId_SmartOltOltId_Board_Port",
                table: "Onus",
                columns: new[] { "TenantId", "SmartOltOltId", "Board", "Port" });

            migrationBuilder.CreateIndex(
                name: "IX_Onus_TenantId_UniqueExternalId",
                table: "Onus",
                columns: new[] { "TenantId", "UniqueExternalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OnuSignalHistories_TenantId_OnuId_RecordedUtc",
                table: "OnuSignalHistories",
                columns: new[] { "TenantId", "OnuId", "RecordedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TenantIntegrations_TenantId",
                table: "TenantIntegrations",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Subdomain",
                table: "Tenants",
                column: "Subdomain",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_TenantId_Email",
                table: "Users",
                columns: new[] { "TenantId", "Email" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CableReserves");

            migrationBuilder.DropTable(
                name: "CoverageQueryLogs");

            migrationBuilder.DropTable(
                name: "DistributionCabinets");

            migrationBuilder.DropTable(
                name: "FiberRoutes");

            migrationBuilder.DropTable(
                name: "MassOutageAlerts");

            migrationBuilder.DropTable(
                name: "NapBoxes");

            migrationBuilder.DropTable(
                name: "Olts");

            migrationBuilder.DropTable(
                name: "Onus");

            migrationBuilder.DropTable(
                name: "OnuSignalHistories");

            migrationBuilder.DropTable(
                name: "TenantIntegrations");

            migrationBuilder.DropTable(
                name: "Tenants");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
