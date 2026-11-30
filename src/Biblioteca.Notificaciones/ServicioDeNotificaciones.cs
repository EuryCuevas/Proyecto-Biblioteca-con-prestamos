using Biblioteca.Identidad;
using Biblioteca.Identidad.Persistencia;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Nucleo.Notificacion;
using Biblioteca.Notificaciones.Entidades;
using Biblioteca.Notificaciones.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Notificaciones;

/// <summary>
/// Operaciones que un usuario hace sobre SU bandeja y su preferencia de canal.
/// El controlador sólo traduce HTTP: la propiedad se comprueba aquí (RF-NOT-04/05/07).
/// </summary>
public interface IServicioDeNotificaciones
{
    Task<IReadOnlyList<Notificacion>> ListarMiasAsync(Guid usuarioId, CancellationToken cancelacion = default);

    Task MarcarLeidaAsync(Guid usuarioId, Guid notificacionId, CancellationToken cancelacion = default);

    Task DesactivarCorreoAsync(Guid usuarioId, CancellationToken cancelacion = default);

    Task ActivarCorreoAsync(Guid usuarioId, CancellationToken cancelacion = default);
}

/// <summary>
/// Motor de notificaciones (pieza 4). Entrega por dos canales: escribe la fila en
/// la bandeja interna y, salvo preferencia en contra, encola un correo. Nunca
/// abre SMTP: el envío lo hace el procesador independiente (RF-NOT-06, 08, 09).
/// </summary>
public sealed class ServicioDeNotificaciones(
    IDbContextFactory<NotificacionesDbContext> fabrica,
    IDbContextFactory<IdentidadDbContext> fabricaIdentidad,
    IEncolaCorreo encolaCorreo,
    TimeProvider reloj) : IServicioDeNotificaciones, IPublicaNotificacion
{
    public async Task<IReadOnlyList<Notificacion>> ListarMiasAsync(
        Guid usuarioId,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        return await db.Notificaciones
            .AsNoTracking()
            .Where(n => n.UsuarioId == usuarioId)
            .OrderByDescending(n => n.CreadaEn)
            .ToListAsync(cancelacion);
    }

    public async Task MarcarLeidaAsync(
        Guid usuarioId,
        Guid notificacionId,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var notificacion = await db.Notificaciones
            .FirstOrDefaultAsync(n => n.Id == notificacionId && n.UsuarioId == usuarioId, cancelacion);

        if (notificacion is null)
        {
            throw ExcepcionDominio.NoEncontrado(
                "notificacion.noEncontrada",
                "La notificación no existe o no pertenece al usuario.");
        }

        if (!notificacion.Leida)
        {
            notificacion.Leida = true;
            notificacion.LeidaEn = reloj.GetUtcNow();
            await db.SaveChangesAsync(cancelacion);
        }
    }

    public async Task DesactivarCorreoAsync(Guid usuarioId, CancellationToken cancelacion = default)
        => await CambiarPreferenciaAsync(usuarioId, false, cancelacion);

    public async Task ActivarCorreoAsync(Guid usuarioId, CancellationToken cancelacion = default)
        => await CambiarPreferenciaAsync(usuarioId, true, cancelacion);

    public async Task PublicarAsync(DatosDeNotificacion datos, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        // H-03: si el mismo evento se publica dos veces (por ejemplo, por un
        // reintento del publicador), la bandeja y el correo no se duplican.
        if (datos.ReferenciaId.HasValue
            && await db.Notificaciones.AnyAsync(
                n => n.UsuarioId == datos.DestinatarioId
                     && n.Tipo == datos.Tipo
                     && n.ReferenciaId == datos.ReferenciaId,
                cancelacion))
        {
            return;
        }

        db.Notificaciones.Add(new Notificacion
        {
            UsuarioId = datos.DestinatarioId,
            Tipo = datos.Tipo,
            Titulo = datos.Titulo,
            Cuerpo = datos.Cuerpo,
            ReferenciaId = datos.ReferenciaId,
            CreadaEn = reloj.GetUtcNow()
        });
        await db.SaveChangesAsync(cancelacion);

        await EncolarSiCorreoActivoAsync(datos, cancelacion);
    }

    public async Task PublicarAdministradoresAsync(
        string tipo,
        string titulo,
        string cuerpo,
        Guid? referenciaId = null,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabricaIdentidad.CreateDbContextAsync(cancelacion);
        var administradores = await db.Usuarios
            .AsNoTracking()
            .Where(u => u.Rol == Rol.Administrador && u.Activo)
            .Select(u => u.Id)
            .ToListAsync(cancelacion);

        foreach (var id in administradores)
        {
            await PublicarAsync(
                new DatosDeNotificacion(id, tipo, titulo, cuerpo, referenciaId),
                cancelacion);
        }
    }

    private async Task CambiarPreferenciaAsync(
        Guid usuarioId,
        bool correoActivo,
        CancellationToken cancelacion)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var preferencia = await db.Preferencias
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId, cancelacion);

        if (preferencia is null)
        {
            db.Preferencias.Add(new PreferenciaDeNotificacion
            {
                UsuarioId = usuarioId,
                CorreoActivo = correoActivo,
                ActualizadaEn = reloj.GetUtcNow()
            });
        }
        else
        {
            preferencia.CorreoActivo = correoActivo;
            preferencia.ActualizadaEn = reloj.GetUtcNow();
        }

        await db.SaveChangesAsync(cancelacion);
    }

    private async Task EncolarSiCorreoActivoAsync(
        DatosDeNotificacion datos,
        CancellationToken cancelacion)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var preferencia = await db.Preferencias
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == datos.DestinatarioId, cancelacion);

        // Sin fila el correo está activo; con la fila desactivada no se encola
        // nada, pero la notificación interna ya quedó guardada (RF-NOT-07).
        if (preferencia is not null && !preferencia.CorreoActivo)
        {
            return;
        }

        await using var identidad = await fabricaIdentidad.CreateDbContextAsync(cancelacion);
        var correo = await identidad.Usuarios
            .AsNoTracking()
            .Where(u => u.Id == datos.DestinatarioId)
            .Select(u => u.Correo)
            .FirstOrDefaultAsync(cancelacion);

        if (string.IsNullOrWhiteSpace(correo))
        {
            return;
        }

        try
        {
            await encolaCorreo.EncolarAsync(
                correo,
                datos.Titulo,
                datos.Cuerpo,
                plantilla: "notificacion",
                datoPlantilla: datos.Tipo,
                cancelacion: cancelacion);
        }
        catch (ExcepcionDominio ex) when (ex.Codigo == "correo.destinatarioInvalido")
        {
            // H-01: el correo es un canal best-effort. Un destino mal formado se
            // rechaza con código estable, pero no puede tumbar la operación que
            // originó el evento: la notificación interna ya quedó guardada.
        }
    }
}
