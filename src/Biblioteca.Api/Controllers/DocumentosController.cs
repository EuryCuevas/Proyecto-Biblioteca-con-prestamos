using System.Security.Claims;
using Biblioteca.Documentos;
using Biblioteca.Documentos.Entidades;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Autorizacion;
using Microsoft.AspNetCore.Mvc;

namespace Biblioteca.Api.Controllers;

/// <summary>
/// Manejador de documentos: subir, listar, descargar y eliminar (RF-DOC-01..04).
///
/// Este controlador sólo traduce HTTP —multipart, query string, JSON— en llamadas
/// al <see cref="IServicioDeDocumentos"/> (RD-02). Las reglas de dominio no
/// están aquí: quién ve qué en el listado, quién descarga y qué significa
/// «eliminar» lo decide la pieza, de modo que invocar la operación por fuera de
/// la interfaz recibe el mismo rechazo (RD-06).
/// </summary>
/// <remarks>
/// Las cuatro acciones declaran su operación y la política exige sesión válida
/// con el rol autorizado. El solicitante y su rol se toman de la sesión y se
/// entregan al servicio como datos; la decisión queda en el Core.
/// </remarks>
[ApiController]
[Route("documentos")]
public sealed class DocumentosController(IServicioDeDocumentos documentos) : ControllerBase
{
    private Guid UsuarioActual()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(id!);
    }

    private bool EsAdministrador() => User.IsInRole(Rol.Administrador.ToString());

    /// <summary>
    /// Sube un documento (RF-DOC-01). El archivo llega como parte
    /// <c>multipart/form-data</c> llamada «archivo». Registra nombre, tipo,
    /// tamaño, fecha y quién lo subió, y responde con el registro completo.
    /// </summary>
    [HttpPost]
    [RequiereOperacion(Operaciones.DocumentosSubir)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Subir(
        [FromForm(Name = "archivo")] IFormFile? archivo,
        CancellationToken cancelacion)
    {
        // El Stream nulo cuando la parte no llegó: el servicio lo traduce a un
        // rechazo controlado «No se recibió ningún archivo» (RD-07).
        var documento = await documentos.SubirAsync(
            UsuarioActual(),
            archivo?.FileName ?? string.Empty,
            archivo?.ContentType ?? string.Empty,
            archivo?.OpenReadStream(),
            cancelacion);

        return StatusCode(StatusCodes.Status201Created, documento);
    }

    /// <summary>
    /// Lista los documentos que el usuario tiene permitido ver (RF-DOC-02):
    /// los suyos, sin eliminados; el Administrador ve los de todos.
    /// </summary>
    [HttpGet]
    [RequiereOperacion(Operaciones.DocumentosListar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancelacion)
    {
        var listado = await documentos.ListarAsync(UsuarioActual(), EsAdministrador(), cancelacion);
        return Ok(listado);
    }

    /// <summary>
    /// Descarga un documento (RF-DOC-03). Sólo el dueño o un Administrador lo
    /// logran; cualquier otro usuario recibe un rechazo.
    /// </summary>
    [HttpGet("descargar")]
    [RequiereOperacion(Operaciones.DocumentosDescargar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Descargar(
        [FromQuery] Guid? id,
        CancellationToken cancelacion)
    {
        if (id is null || id == Guid.Empty)
        {
            return BadRequest(new { mensaje = "El id del documento es obligatorio." });
        }

        var (documento, contenido) = await documentos.DescargarAsync(
            id.Value, UsuarioActual(), EsAdministrador(), cancelacion);

        return File(contenido, documento.Tipo, documento.Nombre);
    }

    /// <summary>
    /// Elimina un documento de forma lógica, no física (RF-DOC-04): desaparece
    /// del listado, pero el registro y el archivo siguen existiendo en el
    /// almacenamiento.
    /// </summary>
    [HttpPost("eliminar")]
    [RequiereOperacion(Operaciones.DocumentosEliminar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(
        [FromBody] DocumentoId peticion,
        CancellationToken cancelacion)
    {
        var documento = await documentos.EliminarAsync(
            peticion.Id, UsuarioActual(), EsAdministrador(), cancelacion);

        return Ok(documento);
    }

    public sealed record DocumentoId(Guid Id);
}
