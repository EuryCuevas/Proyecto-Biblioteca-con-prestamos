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

    /// <summary>
    /// Préstamos del socio autenticado. El identificador sale de la sesión, nunca
    /// de la query: un Estándar no puede pedir los préstamos de otro.
    /// </summary>
    [HttpGet("mios")]
    [RequiereOperacion(Operaciones.PrestamosListarMios)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarMios(
        [FromQuery] EstadoPrestamo? estado,
        CancellationToken cancelacion)
        => Ok(await prestamos.ListarMiosAsync(UsuarioActual(), estado, cancelacion));

    /// <summary>
    /// Todos los préstamos, con filtro opcional por estado. Es la bandeja que
    /// necesita el Administrador para aprobar, rechazar o declarar perdido.
    /// </summary>
    [HttpGet]
    [RequiereOperacion(Operaciones.PrestamosListar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(
        [FromQuery] EstadoPrestamo? estado,
        CancellationToken cancelacion)
        => Ok(await prestamos.ListarAsync(estado, cancelacion));

    // Las respuestas van por un registro plano, no por la entidad: la entidad trae
    // las navegaciones Socio↔Prestamos cargadas —Entity Framework las repuebla por
    // los dos extremos— y System.Text.Json se encuentra un ciclo infinito que
    // revienta la respuesta con un 500. Proyectar aquí también cumple RD-08: quien
    // llama ve el préstamo, no el grafo interno del ORM.
    private static RespuestaPrestamo Proyectar(Prestamo prestamo) => new(
        prestamo.Id,
        prestamo.SocioId,
        prestamo.EjemplarId,
        prestamo.Estado,
        prestamo.SolicitadoEn,
        prestamo.EntregadoEn,
        prestamo.ResueltoEn,
        prestamo.FechaLimite,
        prestamo.Motivo,
        prestamo.MultaUsd,
        prestamo.TasaUsada,
        prestamo.MultaDop,
        prestamo.MultaCalculadaEn);

    [HttpPost("solicitar")]
    [RequiereOperacion(Operaciones.PrestamosSolicitar)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Solicitar([FromBody] SolicitudPrestamo peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.SolicitarAsync(UsuarioActual(), peticion.EjemplarId, cancelacion);
        return StatusCode(StatusCodes.Status201Created, Proyectar(prestamo));
    }

    [HttpPost("aprobar")]
    [RequiereOperacion(Operaciones.PrestamosAprobar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Aprobar([FromBody] PrestamoId peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.AprobarAsync(peticion.Id, UsuarioActual(), cancelacion);
        return Ok(Proyectar(prestamo));
    }

    [HttpPost("rechazar")]
    [RequiereOperacion(Operaciones.PrestamosRechazar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Rechazar([FromBody] PrestamoRechazar peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.RechazarAsync(peticion.Id, UsuarioActual(), peticion.Motivo, cancelacion);
        return Ok(Proyectar(prestamo));
    }

    [HttpPost("devolver")]
    [RequiereOperacion(Operaciones.PrestamosDevolver)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Devolver([FromBody] PrestamoId peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.DevolverAsync(peticion.Id, UsuarioActual(), cancelacion);
        return Ok(Proyectar(prestamo));
    }

    [HttpPost("declarar-perdido")]
    [RequiereOperacion(Operaciones.PrestamosDeclararPerdido)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeclararPerdido([FromBody] PrestamoRechazar peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.DeclararPerdidoAsync(peticion.Id, UsuarioActual(), peticion.Motivo, cancelacion);
        return Ok(Proyectar(prestamo));
    }

    [HttpPost("solicitar-especial")]
    [RequiereOperacion(Operaciones.PrestamosSolicitarEspecial)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SolicitarEspecial([FromBody] SolicitudPrestamo peticion, CancellationToken cancelacion)
    {
        var prestamo = await prestamos.SolicitarEspecialAsync(UsuarioActual(), peticion.EjemplarId, cancelacion);
        return StatusCode(StatusCodes.Status201Created, Proyectar(prestamo));
    }

    public sealed record SolicitudPrestamo(Guid EjemplarId);
    public sealed record PrestamoId(Guid Id);
    public sealed record PrestamoRechazar(Guid Id, string Motivo);

    /// <summary>
    /// Lo que se devuelve de un préstamo: sus datos, sin las navegaciones de la
    /// entidad ni nada del grafo interno de Entity Framework.
    /// </summary>
    public sealed record RespuestaPrestamo(
        Guid Id,
        Guid SocioId,
        Guid EjemplarId,
        EstadoPrestamo Estado,
        DateTimeOffset SolicitadoEn,
        DateTimeOffset? EntregadoEn,
        DateTimeOffset? ResueltoEn,
        DateTimeOffset? FechaLimite,
        string? Motivo,
        decimal? MultaUsd,
        decimal? TasaUsada,
        decimal? MultaDop,
        DateTimeOffset? MultaCalculadaEn);
}
