using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BaptisteTellier.Plugin.VaultAdvisor.Storage.Migrations
{
    /// <inheritdoc />
    public partial class MeasuredSizes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "DailyBytes",
                table: "Machines",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FullBytes",
                table: "Machines",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeasureMessage",
                table: "Collection",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DailyBytes",
                table: "Machines");

            migrationBuilder.DropColumn(
                name: "FullBytes",
                table: "Machines");

            migrationBuilder.DropColumn(
                name: "MeasureMessage",
                table: "Collection");
        }
    }
}
