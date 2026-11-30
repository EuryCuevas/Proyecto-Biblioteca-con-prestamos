using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Biblioteca.Api.Migraciones.Auditoria
{
    /// <inheritdoc />
    public partial class CrearHistorialDeAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RegistroAuditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioQueActuo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntidadAfectada = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntidadId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FechaHora = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ValorAnterior = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ValorNuevo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistroAuditoria", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistroAuditoria_EntidadAfectada_EntidadId",
                table: "RegistroAuditoria",
                columns: new[] { "EntidadAfectada", "EntidadId" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistroAuditoria_FechaHora",
                table: "RegistroAuditoria",
                column: "FechaHora");

            migrationBuilder.CreateIndex(
                name: "IX_RegistroAuditoria_UsuarioQueActuo_FechaHora",
                table: "RegistroAuditoria",
                columns: new[] { "UsuarioQueActuo", "FechaHora" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegistroAuditoria");
        }
    }
}
