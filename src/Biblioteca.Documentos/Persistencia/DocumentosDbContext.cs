using Biblioteca.Documentos.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Documentos.Persistencia;

/// <summary>
/// Contexto de persistencia de la pieza 3 del Core (Manejador de documentos).
/// Es dueño de su propia tabla —<c>Documento</c>— y no comparte contexto con las
/// otras piezas (RD-01, RD-03).
/// </summary>
public sealed class DocumentosDbContext(DbContextOptions<DocumentosDbContext> opciones)
    : DbContext(opciones)
{
    public DbSet<Documento> Documentos => Set<Documento>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);

        modelo.Entity<Documento>(entidad =>
        {
            entidad.ToTable("Documento");
            entidad.HasKey(d => d.Id);

            entidad.Property(d => d.Nombre).HasMaxLength(300).IsRequired();
            entidad.Property(d => d.Tipo).HasMaxLength(150).IsRequired();
            entidad.Property(d => d.TamanoEnBytes);
            entidad.Property(d => d.SubidoEn).HasColumnType("datetimeoffset").IsRequired();
            entidad.Property(d => d.EliminadoEn).HasColumnType("datetimeoffset");

            // El listado de un usuario filtra por dueño (RF-DOC-02) y por vivos
            // (RF-DOC-04): ambos índices sostienen esa consulta.
            entidad.HasIndex(d => d.SubidoPorId);
            entidad.HasIndex(d => d.EliminadoEn);
        });
    }
}
