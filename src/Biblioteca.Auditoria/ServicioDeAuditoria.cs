using Biblioteca.Nucleo.Auditoria;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Auditoria.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Auditoria;

/// <summary>
/// Escribe el historial y lo consulta sólo para el Administrador (RF-AUD-01, 06, 07).
/// Las reglas de acceso y de filtros viven aquí, no en el controlador (RD-02, RD-06).
/// </summary>
public interface IServicioDeAuditoria
{
    Task<IReadOnlyList<RegistroAuditoria>> ConsultarAsync(
        bool esAdministrador,
        Guid? usuarioId,
        string? entidad,
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken cancelacion = default);
}

public sealed class ServicioDeAuditoria(
    IDbContextFactory<AuditoriaDbContext> fabrica)
    : IServicioDeAuditoria, IPublicaAuditoria
{
    public async Task PublicarAsync(EntradaAuditoria entrada, CancellationToken cancelacion = default)
    {
        if (string.IsNullOrWhiteSpace(entrada.UsuarioQueActuo)
            || string.IsNullOrWhiteSpace(entrada.Accion)
            || string.IsNullOrWhiteSpace(entrada.EntidadAfectada)
            || string.IsNullOrWhiteSpace(entrada.EntidadId))
        {
            throw ExcepcionDominio.Validacion(
                "auditoria.datosIncompletos",
                "El registro de auditoría está incompleto.");
        }

        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        db.Registros.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioQueActuo = entrada.UsuarioQueActuo,
            Accion = entrada.Accion,
            EntidadAfectada = entrada.EntidadAfectada,
            EntidadId = entrada.EntidadId,
            FechaHora = entrada.FechaHora.ToUniversalTime(),
            ValorAnterior = entrada.ValorAnterior ?? "null",
            ValorNuevo = entrada.ValorNuevo ?? "null"
        });
        await db.SaveChangesAsync(cancelacion);
    }

    public async Task<IReadOnlyList<RegistroAuditoria>> ConsultarAsync(
        bool esAdministrador,
        Guid? usuarioId,
        string? entidad,
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken cancelacion = default)
    {
        // RD-06: la decisión se repite aquí aunque la acción ya tenga su operación.
        if (!esAdministrador)
        {
            throw ExcepcionDominio.NoAutorizado(
                "auditoria.accesoDenegado",
                "El historial de auditoría está reservado al Administrador.");
        }

        if (desde.HasValue && hasta.HasValue && desde > hasta)
        {
            throw ExcepcionDominio.Validacion(
                "auditoria.rangoInvalido",
                "La fecha inicial no puede ser posterior a la final.");
        }

        var entidadNormalizada = string.IsNullOrWhiteSpace(entidad) ? null : entidad.Trim();
        if (entidadNormalizada is not null
            && !VocabularioDeAuditoria.Entidades.Contains(entidadNormalizada, StringComparer.Ordinal))
        {
            throw ExcepcionDominio.Validacion(
                "auditoria.entidadInvalida",
                "La entidad indicada no es una entidad auditada.");
        }

        var inicio = desde.HasValue
            ? new DateTimeOffset(desde.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
            : (DateTimeOffset?)null;
        var fin = hasta.HasValue
            ? new DateTimeOffset(hasta.Value.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero)
            : (DateTimeOffset?)null;

        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        IQueryable<RegistroAuditoria> consulta = db.Registros.AsNoTracking();

        if (usuarioId.HasValue)
        {
            var id = usuarioId.Value.ToString();
            consulta = consulta.Where(r => r.UsuarioQueActuo == id);
        }

        if (entidadNormalizada is not null)
        {
            consulta = consulta.Where(r => r.EntidadAfectada == entidadNormalizada);
        }

        if (inicio.HasValue)
        {
            consulta = consulta.Where(r => r.FechaHora >= inicio.Value);
        }

        if (fin.HasValue)
        {
            consulta = consulta.Where(r => r.FechaHora <= fin.Value);
        }

        return await consulta
            .OrderByDescending(r => r.FechaHora)
            .ToListAsync(cancelacion);
    }
}
