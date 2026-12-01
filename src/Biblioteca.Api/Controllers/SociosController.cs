using System.Security.Claims;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

/// <summary>
/// Inscripción del usuario autenticado y consulta administrativa de socios.
///
/// La creación del socio ocurre en <see cref="IServicioDeSocios.AsegurarAsync"/>
/// al abrir sesión. Estas rutas no aceptan un identificador de usuario en el
/// cuerpo: el socio propio se resuelve siempre desde la sesión.
/// </summary>
[ApiController]
[Route("socios")]
public sealed class SociosController(IServicioDeSocios socios) : ControllerBase
{
    private Guid UsuarioActual()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(id!);
    }

    /// <summary>Datos del socio del usuario autenticado, creándolo si aún no existe.</summary>
    [HttpGet("mio")]
    [RequiereOperacion(Operaciones.SociosConsultarMio)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Mio(CancellationToken cancelacion)
        => Ok(await socios.AsegurarAsync(UsuarioActual(), cancelacion));

    /// <summary>Listado de socios para la administración de préstamos.</summary>
    [HttpGet]
    [RequiereOperacion(Operaciones.SociosListar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancelacion)
        => Ok(await socios.ListarAsync(cancelacion));
}
