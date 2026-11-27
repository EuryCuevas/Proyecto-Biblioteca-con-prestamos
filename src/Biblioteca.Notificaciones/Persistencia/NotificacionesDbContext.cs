using Biblioteca.Notificaciones.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Notificaciones.Persistencia;

/// <summary>
/// Contexto de la pieza 4 (Notificaciones). Es dueño de la bandeja interna y de
/// la preferencia de canal; no comparte contexto con Identidad ni con Correo
/// (RD-01, RD-03). El proveedor SQL Server se registra en el host.
/// </summary>
public sealed class NotificacionesDbContext(DbContextOptions<NotificacionesDbContext> opciones)
    : DbContext(opciones)
{
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();

    public DbSet<PreferenciaDeNotificacion> Preferencias => Set<PreferenciaDeNotificacion>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);

        modelo.Entity<Notificacion>(entidad =>
        {
            entidad.ToTable("Notificacion");
            entidad.HasKey(n => n.Id);

            entidad.Property(n => n.Tipo).HasMaxLength(100).IsRequired();
            entidad.Property(n => n.Titulo).HasMaxLength(200).IsRequired();
            entidad.Property(n => n.Cuerpo).HasMaxLength(4000).IsRequired();
            entidad.Property(n => n.CreadaEn).HasColumnType("datetimeoffset").IsRequired();
            entidad.Property(n => n.LeidaEn).HasColumnType("datetimeoffset");

            // La bandeja se lista siempre por dueño (RF-NOT-04) y se distingue
            // rápido entre leídas y no leídas (RF-NOT-04/05).
            entidad.HasIndex(n => new { n.UsuarioId, n.Leida });
            entidad.HasIndex(n => n.ReferenciaId);
        });

        modelo.Entity<PreferenciaDeNotificacion>(entidad =>
        {
            entidad.ToTable("PreferenciaDeNotificacion");
            entidad.HasKey(p => p.UsuarioId);
            entidad.Property(p => p.CorreoActivo).IsRequired();
            entidad.Property(p => p.ActualizadaEn).HasColumnType("datetimeoffset");
        });
    }
}
