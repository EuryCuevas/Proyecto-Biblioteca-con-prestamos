using System.Security.Claims;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Biblioteca.Notificaciones;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

/// <summary>
/// Bandeja interna y preferencia de canal del usuario autenticado (RF-NOT-04..07).
/// El identificador del usuario se toma de la sesión, nunca del cuerpo de la
/// petición: así nadie puede listar ni marcar las notificaciones de otro.
/// </summary>
[ApiController]
[Route("notificaciones")]
public sealed class NotificacionesController(IServicioDeNotificaciones notificaciones) : ControllerBase
{
    private Guid UsuarioActual()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(id!);
    }

    /// <summary>Notificaciones propias, con <c>leida</c> distinguiendo leídas de no leídas.</summary>
    [HttpGet]
    [RequiereOperacion(Operaciones.NotificacionesConsultar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Listar(CancellationToken cancelacion)
        => Ok(await notificaciones.ListarMiasAsync(UsuarioActual(), cancelacion));

    /// <summary>Marca como leída una notificación propia; la de otro usuario se rechaza.</summary>
    [HttpPost("{id:guid}/leer")]
    [RequiereOperacion(Operaciones.NotificacionesMarcarLeida)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarcarLeida(Guid id, CancellationToken cancelacion)
    {
        await notificaciones.MarcarLeidaAsync(UsuarioActual(), id, cancelacion);
        return NoContent();
    }

    /// <summary>Desactiva el canal de correo sin tocar la bandeja interna (RF-NOT-07).</summary>
    [HttpPost("correo/desactivar")]
    [RequiereOperacion(Operaciones.NotificacionesConfigurarCorreo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DesactivarCorreo(CancellationToken cancelacion)
    {
        await notificaciones.DesactivarCorreoAsync(UsuarioActual(), cancelacion);
        return NoContent();
    }

    /// <summary>Vuelve a activar el canal de correo (RF-NOT-07).</summary>
    [HttpPost("correo/activar")]
    [RequiereOperacion(Operaciones.NotificacionesConfigurarCorreo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ActivarCorreo(CancellationToken cancelacion)
    {
        await notificaciones.ActivarCorreoAsync(UsuarioActual(), cancelacion);
        return NoContent();
    }
}
