using Biblioteca.Nucleo.Errores;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Auditoria.Persistencia;

/// <summary>
/// Contexto de la Pieza 6. Acepta inserciones, pero rechaza cualquier intento de
/// modificar o borrar un registro desde la aplicación (RF-AUD-06).
/// </summary>
public sealed class AuditoriaDbContext(DbContextOptions<AuditoriaDbContext> opciones)
    : DbContext(opciones)
{
    public DbSet<RegistroAuditoria> Registros => Set<RegistroAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);

        modelo.Entity<RegistroAuditoria>(entidad =>
        {
            entidad.ToTable("RegistroAuditoria");
            entidad.HasKey(r => r.Id);

            entidad.Property(r => r.UsuarioQueActuo).HasMaxLength(100).IsRequired();
            entidad.Property(r => r.Accion).HasMaxLength(100).IsRequired();
            entidad.Property(r => r.EntidadAfectada).HasMaxLength(100).IsRequired();
            entidad.Property(r => r.EntidadId).HasMaxLength(100).IsRequired();
            entidad.Property(r => r.FechaHora).HasColumnType("datetimeoffset").IsRequired();
            entidad.Property(r => r.ValorAnterior).HasMaxLength(4000).IsRequired();
            entidad.Property(r => r.ValorNuevo).HasMaxLength(4000).IsRequired();

            entidad.HasIndex(r => new { r.UsuarioQueActuo, r.FechaHora });
            entidad.HasIndex(r => new { r.EntidadAfectada, r.EntidadId });
            entidad.HasIndex(r => r.FechaHora);
        });
    }

    public override int SaveChanges()
    {
        RechazarCambiosProhibidos();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancelacion = default)
    {
        RechazarCambiosProhibidos();
        return base.SaveChangesAsync(cancelacion);
    }

    private void RechazarCambiosProhibidos()
    {
        var prohibido = ChangeTracker.Entries<RegistroAuditoria>()
            .Any(r => r.State is EntityState.Modified or EntityState.Deleted);

        if (prohibido)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "auditoria.inmutable",
                "El historial de auditoría no se puede modificar ni borrar.");
        }
    }
}
