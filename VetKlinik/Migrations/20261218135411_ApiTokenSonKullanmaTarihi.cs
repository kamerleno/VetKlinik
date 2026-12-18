using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations;

/// <inheritdoc />
public partial class _20261218135411_ApiTokenSonKullanmaTarihi : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "SonKullanmaTarihi",
            table: "ApiTokenlar",
            type: "datetime2",
            nullable: true);

        migrationBuilder.Sql(
            "UPDATE [ApiTokenlar] SET [SonKullanmaTarihi] = DATEADD(day, 30, [OlusturmaTarihi])");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "SonKullanmaTarihi",
            table: "ApiTokenlar");
    }
}
