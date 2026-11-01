using System.Security.Claims;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

[ApiController]
[Route("prestamos")]
public sealed class PrestamosController(IServicioDePrestamos prestamos) : ControllerBase
{
    private Guid UsuarioActual()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(id!);
    }

    [HttpPost("solicitar")]
    [RequiereOperacion(Operaciones.PrestamosSolicitar)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Solicitar([FromBody] SolicitudPrestamo peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.SolicitarAsync(UsuarioActual(), peticion.EjemplarId, cancelacion);
        return StatusCode(StatusCodes.Status201Created, prestamo);
    }

    [HttpPost("aprobar")]
    [RequiereOperacion(Operaciones.PrestamosAprobar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Aprobar([FromBody] PrestamoId peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.AprobarAsync(peticion.Id, UsuarioActual(), cancelacion);
        return Ok(prestamo);
    }

    [HttpPost("rechazar")]
    [RequiereOperacion(Operaciones.PrestamosRechazar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Rechazar([FromBody] PrestamoRechazar peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.RechazarAsync(peticion.Id, UsuarioActual(), peticion.Motivo, cancelacion);
        return Ok(prestamo);
    }

    [HttpPost("devolver")]
    [RequiereOperacion(Operaciones.PrestamosDevolver)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Devolver([FromBody] PrestamoId peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.DevolverAsync(peticion.Id, UsuarioActual(), cancelacion);
        return Ok(prestamo);
    }

    [HttpPost("declarar-perdido")]
    [RequiereOperacion(Operaciones.PrestamosDeclararPerdido)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeclararPerdido([FromBody] PrestamoRechazar peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.DeclararPerdidoAsync(peticion.Id, UsuarioActual(), peticion.Motivo, cancelacion);
        return Ok(prestamo);
    }

    [HttpPost("solicitar-especial")]
    [RequiereOperacion(Operaciones.PrestamosSolicitarEspecial)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SolicitarEspecial([FromBody] SolicitudPrestamo peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.SolicitarEspecialAsync(UsuarioActual(), peticion.EjemplarId, cancelacion);
        return StatusCode(StatusCodes.Status201Created, prestamo);
    }

    public sealed record SolicitudPrestamo(Guid EjemplarId);
    public sealed record PrestamoId(Guid Id);
    public sealed record PrestamoRechazar(Guid Id, string Motivo);
}