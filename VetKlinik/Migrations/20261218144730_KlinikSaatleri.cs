using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations;

/// <inheritdoc />
public partial class _20261218144730_KlinikSaatleri : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "KlinikSaatleri",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Gun = table.Column<int>(type: "int", nullable: false),
                Kapali = table.Column<bool>(type: "bit", nullable: false),
                Acilis = table.Column<TimeOnly>(type: "time", nullable: false),
                Kapanis = table.Column<TimeOnly>(type: "time", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KlinikSaatleri", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_KlinikSaatleri_Gun",
            table: "KlinikSaatleri",
            column: "Gun",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "KlinikSaatleri");
    }
}
