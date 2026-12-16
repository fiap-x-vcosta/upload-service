using Infrastructure.Database;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261216060000_AddNomeNormalizadoFiltro")]
public partial class AddNomeNormalizadoFiltro : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION normalize_nome_filtro(nome character varying)
            RETURNS text
            LANGUAGE sql
            IMMUTABLE
            PARALLEL SAFE
            AS $$
              SELECT regexp_replace(lower(trim(both from coalesce(nome, ''))), '[^[:alnum:]]', '', 'g');
            $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP FUNCTION IF EXISTS normalize_nome_filtro(character varying);");
    }
}
