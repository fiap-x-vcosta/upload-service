using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations;

public partial class RemapStatusVideoCriandoZip : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE videos SET "Status" = 10 WHERE "Status" = 9;
            UPDATE videos SET "Status" = 9 WHERE "Status" = 8;
            UPDATE videos SET "Status" = 8 WHERE "Status" = 7;
            UPDATE videos SET "Status" = 7 WHERE "Status" = 6;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE videos SET "Status" = 5 WHERE "Status" = 6;
            UPDATE videos SET "Status" = 6 WHERE "Status" = 7;
            UPDATE videos SET "Status" = 7 WHERE "Status" = 8;
            UPDATE videos SET "Status" = 8 WHERE "Status" = 9;
            UPDATE videos SET "Status" = 9 WHERE "Status" = 10;
            """);
    }
}
