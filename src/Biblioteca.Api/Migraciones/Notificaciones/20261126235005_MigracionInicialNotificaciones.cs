using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Biblioteca.Api.Migraciones.Notificaciones
{
    /// <inheritdoc />
    public partial class MigracionInicialNotificaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notificacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Cuerpo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Leida = table.Column<bool>(type: "bit", nullable: false),
                    CreadaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LeidaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReferenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificacion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PreferenciaDeNotificacion",
                columns: table => new
                {
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreoActivo = table.Column<bool>(type: "bit", nullable: false),
                    ActualizadaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreferenciaDeNotificacion", x => x.UsuarioId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notificacion_ReferenciaId",
                table: "Notificacion",
                column: "ReferenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_Notificacion_UsuarioId_Leida",
                table: "Notificacion",
                columns: new[] { "UsuarioId", "Leida" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notificacion");

            migrationBuilder.DropTable(
                name: "PreferenciaDeNotificacion");
        }
    }
}
