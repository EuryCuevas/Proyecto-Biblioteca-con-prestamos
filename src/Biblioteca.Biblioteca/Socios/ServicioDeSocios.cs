using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Nucleo.Errores;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Biblioteca.Socios;

/// <summary>
/// Crea y consulta la inscripción de un usuario como socio.
///
/// La creación es perezosa y ocurre en el host al abrir sesión. Si se hiciera al
/// registrar la cuenta, el alta del Core quedaría a medias cuando fallara este
/// contexto; si se hiciera al activar el enlace, un fallo dejaría la cuenta activa
/// sin socio y sin forma de reintentar la activación. Al abrir sesión, en cambio,
/// el usuario puede volver a intentarlo.
/// </summary>
public sealed class ServicioDeSocios(
    IDbContextFactory<BibliotecaDbContext> fabrica,
    TimeProvider? reloj = null) : IServicioDeSocios
{
    private readonly TimeProvider reloj = reloj ?? TimeProvider.System;

    public async Task<ResumenDeSocio> AsegurarAsync(
        Guid usuarioId,
        CancellationToken cancelacion = default)
    {
        if (usuarioId == Guid.Empty)
        {
            throw ExcepcionDominio.Validacion(
                "socio.usuarioInvalido",
                "El identificador del usuario es obligatorio.");
        }

        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var existente = await db.Socios
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.Id == usuarioId || s.UsuarioId == usuarioId,
                cancelacion);

        if (existente is not null)
        {
            return Proyectar(existente);
        }

        var socio = new Socio
        {
            Id = usuarioId,
            UsuarioId = usuarioId,
            NumeroSocio = GenerarNumeroSocio(usuarioId),
            AltaEn = reloj.GetUtcNow(),
            Activo = true
        };

        db.Socios.Add(socio);

        try
        {
            await db.SaveChangesAsync(cancelacion);
            return Proyectar(socio);
        }
        catch (DbUpdateException)
        {
            // Dos peticiones del mismo usuario pueden abrir sesión a la vez. La
            // unicidad de Id/UsuarioId decide; la perdedora relee la fila que
            // ganó en un contexto nuevo en vez de devolver un 500.
            await using var dbConcurrente = await fabrica.CreateDbContextAsync(cancelacion);
            var concurrente = await dbConcurrente.Socios
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    s => s.Id == usuarioId || s.UsuarioId == usuarioId,
                    cancelacion);

            if (concurrente is not null)
            {
                return Proyectar(concurrente);
            }

            throw;
        }
    }

    public async Task<ResumenDeSocio?> ObtenerPorUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var socio = await db.Socios
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.Id == usuarioId || s.UsuarioId == usuarioId,
                cancelacion);

        return socio is null ? null : Proyectar(socio);
    }

    public async Task<IReadOnlyList<ResumenDeSocio>> ListarAsync(
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        return await db.Socios
            .AsNoTracking()
            .OrderBy(s => s.NumeroSocio)
            .Select(s => new ResumenDeSocio(
                s.Id,
                s.UsuarioId,
                s.NumeroSocio,
                s.AltaEn,
                s.Activo,
                s.LimitePrestamosSimultaneos,
                s.LimitePrestamosVencidos))
            .ToListAsync(cancelacion);
    }

    /// <summary>
    /// Número legible y determinista. Cabe en los 20 caracteres de la columna y
    /// no depende de contar filas, que sería una carrera entre dos altas.
    /// </summary>
    private static string GenerarNumeroSocio(Guid usuarioId) =>
        $"SOC-{usuarioId:N}"[..20];

    private static ResumenDeSocio Proyectar(Socio socio) => new(
        socio.Id,
        socio.UsuarioId,
        socio.NumeroSocio,
        socio.AltaEn,
        socio.Activo,
        socio.LimitePrestamosSimultaneos,
        socio.LimitePrestamosVencidos);
}
