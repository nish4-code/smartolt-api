using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VisorFtth.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNapBoxIsManual : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsManual",
                table: "NapBoxes",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsManual",
                table: "NapBoxes");
        }
    }
}
