using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

/// <summary>
/// Consultas de catálogo necesarias para solicitar un préstamo: qué obras hay y
/// qué copias están libres. Sólo lectura; el catálogo se administra por siembra o
/// base en esta entrega.
/// </summary>
[ApiController]
[Route("catalogo")]
public sealed class CatalogoController(IServicioDeCatalogo catalogo) : ControllerBase
{
    /// <summary>
    /// Recursos activos con el total de copias y las disponibles. El texto busca
    /// en título, autor, ISBN y género.
    /// </summary>
    [HttpGet("recursos")]
    [RequiereOperacion(Operaciones.CatalogoConsultar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListarRecursos(
        [FromQuery] string? texto,
        [FromQuery] bool soloDisponibles,
        CancellationToken cancelacion)
        => Ok(await catalogo.ListarRecursosAsync(texto, soloDisponibles, cancelacion));

    /// <summary>Copias de un recurso, con su disponibilidad derivada de los préstamos vivos.</summary>
    [HttpGet("recursos/{recursoId:guid}/ejemplares")]
    [RequiereOperacion(Operaciones.CatalogoConsultar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarEjemplares(
        Guid recursoId,
        CancellationToken cancelacion)
        => Ok(await catalogo.ListarEjemplaresAsync(recursoId, cancelacion));
}
