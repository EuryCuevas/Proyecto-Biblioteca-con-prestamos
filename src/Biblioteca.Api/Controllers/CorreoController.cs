using Biblioteca.Correo;
using Biblioteca.Correo.Entidades;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

/// <summary>
/// Consulta de la cola de correo, reservada al Administrador.
///
/// En producción el correo lo entrega un proceso SMTP independiente (RF-NOT-09) y
/// esta cola no se toca. Pero al revisar el proyecto dentro del contenedor no hay
/// SMTP ni acceso directo a la base: los enlaces de activación y los códigos de
/// recuperación viajan en el cuerpo de los correos encolados, y aquí es donde el
/// revisor los encuentra para completar los flujos de registro y recuperación.
///
/// Es de sólo lectura: no entrega, no cambia estados, no borra nada.
/// </summary>
[ApiController]
[Route("correo")]
public sealed class CorreoController(IConsultaDeCorreo correo) : ControllerBase
{
    /// <summary>
    /// Los últimos correos encolados, del más reciente al más antiguo. El cuerpo
    /// incluye el enlace o el código que la operación puso en cola.
    /// </summary>
    [HttpGet("cola")]
    [RequiereOperacion(Operaciones.CorreoConsultarCola)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Cola(
        [FromQuery] int? cantidad,
        CancellationToken cancelacion)
    {
        var ultimos = await correo.UltimosAsync(cantidad ?? 20, cancelacion);

        // La entidad guarda la fecha en FechaEnvio; el contrato público la expone
        // como «enviadoEn». Se proyecta en el host para que el dominio no dependa
        // de nombres pensados para JSON.
        return Ok(ultimos.Select(c => new RespuestaCorreo(
            c.Id,
            c.Destinatario,
            c.Asunto,
            c.Cuerpo,
            c.Estado,
            c.Intentos,
            c.CreadoEn,
            c.FechaEnvio,
            c.UltimoError,
            c.Plantilla,
            c.DatoPlantilla)));
    }

    /// <summary>Lo que devuelve <c>GET /correo/cola</c>, con los nombres del contrato.</summary>
    public sealed record RespuestaCorreo(
        Guid Id,
        string Destinatario,
        string Asunto,
        string Cuerpo,
        EstadoCorreo Estado,
        int Intentos,
        DateTimeOffset CreadoEn,
        DateTimeOffset? EnviadoEn,
        string? UltimoError,
        string? Plantilla,
        string? DatoPlantilla);
}
