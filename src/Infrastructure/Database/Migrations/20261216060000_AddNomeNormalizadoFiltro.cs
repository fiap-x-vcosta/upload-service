using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations;

public partial class AddNomeNormalizadoFiltro : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "NomeNormalizadoFiltro",
            table: "videos",
            type: "character varying(255)",
            maxLength: 255,
            nullable: false,
            defaultValue: "");

        migrationBuilder.Sql(
            """
            UPDATE videos
            SET "NomeNormalizadoFiltro" = regexp_replace(lower(trim(both from "NomeOriginal")), '[^[:alnum:]]', '', 'g');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "NomeNormalizadoFiltro",
            table: "videos");
    }
}
