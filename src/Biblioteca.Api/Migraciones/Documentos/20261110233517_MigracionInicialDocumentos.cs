using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Biblioteca.Api.Migraciones.Documentos
{
    /// <inheritdoc />
    public partial class MigracionInicialDocumentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Documento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TamanoEnBytes = table.Column<long>(type: "bigint", nullable: false),
                    SubidoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubidoPorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EliminadoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documento", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documento_EliminadoEn",
                table: "Documento",
                column: "EliminadoEn");

            migrationBuilder.CreateIndex(
                name: "IX_Documento_SubidoPorId",
                table: "Documento",
                column: "SubidoPorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Documento");
        }
    }
}
