using System.Security.Claims;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Biblioteca.Reportes;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

/// <summary>
/// Consultas agregadas de la práctica 5 (RF-REP-01..05). El controlador sólo lee
/// la sesión y el rango de fechas; el servicio decide el ámbito de los datos y
/// ejecuta el <c>GROUP BY</c>.
/// </summary>
[ApiController]
[Route("reportes")]
public sealed class ReportesController(IServicioDeReportes reportes) : ControllerBase
{
    private Guid UsuarioActual()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(id!);
    }

    private bool EsAdministrador() => User.IsInRole(Rol.Administrador.ToString());

    /// <summary>Cuantas solicitudes hay por estado dentro del período.</summary>
    [HttpGet("solicitudes-por-estado")]
    [RequiereOperacion(Operaciones.ReportesSolicitudesPorEstado)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SolicitudesPorEstado(
        [FromQuery] DateOnly desde,
        [FromQuery] DateOnly hasta,
        CancellationToken cancelacion)
        => Ok(await reportes.SolicitudesPorEstadoAsync(
            desde,
            hasta,
            UsuarioActual(),
            EsAdministrador(),
            cancelacion));

    /// <summary>
    /// Puntualidad de las devoluciones agrupada por editorial: responde a la
    /// pregunta «¿qué tan puntuales son las devoluciones de cada editorial?».
    /// </summary>
    [HttpGet("puntualidad-por-editorial")]
    [RequiereOperacion(Operaciones.ReportesPuntualidadPorEditorial)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> PuntualidadPorEditorial(
        [FromQuery] DateOnly desde,
        [FromQuery] DateOnly hasta,
        CancellationToken cancelacion)
        => Ok(await reportes.PuntualidadPorEditorialAsync(
            desde,
            hasta,
            UsuarioActual(),
            EsAdministrador(),
            cancelacion));
}
