using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Biblioteca.Api.Migraciones.Biblioteca
{
    /// <inheritdoc />
    public partial class MultaDePrestamoPerdido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CostoReposicionUsd",
                table: "Recurso",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MultaCalculadaEn",
                table: "Prestamo",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MultaDop",
                table: "Prestamo",
                type: "decimal(12,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MultaUsd",
                table: "Prestamo",
                type: "decimal(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TasaUsada",
                table: "Prestamo",
                type: "decimal(10,4)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CostoReposicionUsd",
                table: "Recurso");

            migrationBuilder.DropColumn(
                name: "MultaCalculadaEn",
                table: "Prestamo");

            migrationBuilder.DropColumn(
                name: "MultaDop",
                table: "Prestamo");

            migrationBuilder.DropColumn(
                name: "MultaUsd",
                table: "Prestamo");

            migrationBuilder.DropColumn(
                name: "TasaUsada",
                table: "Prestamo");
        }
    }
}
