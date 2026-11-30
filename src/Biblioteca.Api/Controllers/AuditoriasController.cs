using Biblioteca.Auditoria;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

/// <summary>
/// Consulta del historial de auditoría (RF-AUD-06, 07). Sólo existe este endpoint de
/// lectura: no hay acciones de edición ni de borrado. El controlador lee los filtros
/// y la sesión; el servicio decide si el usuario puede verlos (RD-02, RD-06).
/// </summary>
[ApiController]
[Route("auditoria")]
public sealed class AuditoriasController(IServicioDeAuditoria auditoria) : ControllerBase
{
    private bool EsAdministrador() => User.IsInRole(Rol.Administrador.ToString());

    /// <summary>Historial filtrable por usuario, entidad y rango de fechas.</summary>
    [HttpGet]
    [RequiereOperacion(Operaciones.AuditoriaConsultar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Consultar(
        [FromQuery] Guid? usuarioId,
        [FromQuery] string? entidad,
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        CancellationToken cancelacion)
        => Ok(await auditoria.ConsultarAsync(
            EsAdministrador(),
            usuarioId,
            entidad,
            desde,
            hasta,
            cancelacion));
}
