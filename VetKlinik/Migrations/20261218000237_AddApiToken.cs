using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations;

/// <inheritdoc />
public partial class _20261218000237_AddApiToken : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ApiTokenlar",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                KullaniciId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                Etiket = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApiTokenlar", x => x.Id);
                table.ForeignKey(
                    name: "FK_ApiTokenlar_AspNetUsers_KullaniciId",
                    column: x => x.KullaniciId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ApiTokenlar_KullaniciId",
            table: "ApiTokenlar",
            column: "KullaniciId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ApiTokenlar");
    }
}
