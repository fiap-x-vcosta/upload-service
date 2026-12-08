using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoListagemMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "DurationSeconds",
                table: "videos",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Height",
                table: "videos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SizeBytes",
                table: "videos",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Width",
                table: "videos",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DurationSeconds",
                table: "videos");

            migrationBuilder.DropColumn(
                name: "Height",
                table: "videos");

            migrationBuilder.DropColumn(
                name: "SizeBytes",
                table: "videos");

            migrationBuilder.DropColumn(
                name: "Width",
                table: "videos");
        }
    }
}
