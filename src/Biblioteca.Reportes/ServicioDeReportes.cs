using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Persistencia;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Reportes;

/// <summary>Fila del reporte del Core: un estado y cuántas solicitudes hay en él.</summary>
public sealed record FilaSolicitudesPorEstado(EstadoSolicitud Estado, int Total);

/// <summary>
/// Fila del reporte del negocio: una editorial y qué parte de sus préstamos
/// devueltos se devolvió dentro del plazo (RF-REP-02).
/// </summary>
public sealed record FilaPuntualidadPorEditorial(
    string Editorial,
    int Total,
    int ATiempo,
    decimal PorcentajeATiempo);

/// <summary>
/// Consultas de agregación con período y ámbito de visibilidad (RF-REP-01..05).
/// El Administrador ve todos los registros; el Estándar sólo los suyos. Esa
/// decisión se toma aquí, no en el controlador.
/// </summary>
public interface IServicioDeReportes
{
    Task<IReadOnlyList<FilaSolicitudesPorEstado>> SolicitudesPorEstadoAsync(
        DateOnly desde,
        DateOnly hasta,
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken cancelacion = default);

    Task<IReadOnlyList<FilaPuntualidadPorEditorial>> PuntualidadPorEditorialAsync(
        DateOnly desde,
        DateOnly hasta,
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken cancelacion = default);
}

/// <summary>
/// Pieza 5 de la práctica: los dos <c>GROUP BY</c> se ejecutan en SQL a través de
/// EF. Ningún reporte devuelve entidades: sólo filas ya agregadas, sin identificadores
/// de solicitud, préstamo ni socio (RF-REP-01, RF-REP-03, RF-REP-04).
/// </summary>
public sealed class ServicioDeReportes(
    IDbContextFactory<PermisosDbContext> fabricaPermisos,
    IDbContextFactory<BibliotecaDbContext> fabricaBiblioteca) : IServicioDeReportes
{
    public async Task<IReadOnlyList<FilaSolicitudesPorEstado>> SolicitudesPorEstadoAsync(
        DateOnly desde,
        DateOnly hasta,
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken cancelacion = default)
    {
        ValidarRango(desde, hasta);
        var (inicio, fin) = Rango(desde, hasta);

        await using var db = await fabricaPermisos.CreateDbContextAsync(cancelacion);
        IQueryable<SolicitudPermiso> consulta = db.SolicitudesPermiso
            .AsNoTracking()
            .Where(s => s.CreadaEn >= inicio && s.CreadaEn <= fin);

        if (!esAdministrador)
        {
            consulta = consulta.Where(s => s.SolicitanteId == usuarioId);
        }

        var agrupado = await consulta
            .GroupBy(s => s.Estado)
            .Select(grupo => new { Estado = grupo.Key, Total = grupo.Count() })
            .OrderBy(fila => fila.Estado)
            .ToListAsync(cancelacion);

        return agrupado.Select(fila => new FilaSolicitudesPorEstado(fila.Estado, fila.Total)).ToList();
    }

    public async Task<IReadOnlyList<FilaPuntualidadPorEditorial>> PuntualidadPorEditorialAsync(
        DateOnly desde,
        DateOnly hasta,
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken cancelacion = default)
    {
        ValidarRango(desde, hasta);
        var (inicio, fin) = Rango(desde, hasta);

        await using var db = await fabricaBiblioteca.CreateDbContextAsync(cancelacion);
        IQueryable<Prestamo> consulta = db.Prestamos
            .AsNoTracking()
            .Where(p => p.Estado == EstadoPrestamo.Devuelto
                        && p.ResueltoEn != null
                        && p.FechaLimite != null
                        && p.ResueltoEn >= inicio
                        && p.ResueltoEn <= fin);

        if (!esAdministrador)
        {
            consulta = consulta.Where(p => p.Socio!.UsuarioId == usuarioId);
        }

        // El GROUP BY se ejecuta en la base. El porcentaje se calcula después,
        // sobre las filas ya agregadas: es aritmética, no una segunda lectura.
        var agrupado = await consulta
            .GroupBy(p => p.Ejemplar!.Recurso!.Editorial ?? "Sin editorial")
            .Select(grupo => new
            {
                Editorial = grupo.Key,
                Total = grupo.Count(),
                ATiempo = grupo.Count(p => p.ResueltoEn <= p.FechaLimite)
            })
            .OrderBy(fila => fila.Editorial)
            .ToListAsync(cancelacion);

        return agrupado
            .Select(fila => new FilaPuntualidadPorEditorial(
                fila.Editorial,
                fila.Total,
                fila.ATiempo,
                fila.Total == 0 ? 0m : Math.Round(100m * fila.ATiempo / fila.Total, 2)))
            .ToList();
    }

    private static void ValidarRango(DateOnly desde, DateOnly hasta)
    {
        if (desde > hasta)
        {
            throw ExcepcionDominio.Validacion(
                "reporte.rangoInvalido",
                "La fecha 'desde' no puede ser posterior a 'hasta'.");
        }
    }

    private static (DateTimeOffset Inicio, DateTimeOffset Fin) Rango(DateOnly desde, DateOnly hasta)
        => (
            new DateTimeOffset(desde.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)),
            new DateTimeOffset(hasta.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)));
}
