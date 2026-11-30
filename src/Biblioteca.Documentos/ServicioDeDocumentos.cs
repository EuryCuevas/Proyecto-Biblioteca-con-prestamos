using Biblioteca.Documentos.Entidades;
using Biblioteca.Documentos.Persistencia;
using Biblioteca.Nucleo.Auditoria;
using Biblioteca.Nucleo.Errores;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Documentos;

/// <summary>
/// Manejador de documentos: la pieza 3 del Core.
///
/// Las reglas de RF-DOC-01..04 viven aquí y sólo aquí. El host traduce HTTP en
/// llamadas a este servicio (RD-02); las decisiones —qué se lista, quién
/// descarga, qué significa eliminar— son de la pieza, de modo que invocar la
/// operación por fuera de la interfaz recibe el mismo rechazo que por ella
/// (RD-06).
/// </summary>
/// <remarks>
/// La regla de acceso de RF-DOC-03 —dueño o Administrador— recibe al solicitante
/// y su rol como <b>datos</b>: quién llama y qué rol tiene lo establece la sesión;
/// si la pareja «documento ajeno + usuario sin rol» se cumple, se rechaza sin
/// importar por dónde entró la llamada.
/// </remarks>
public sealed class ServicioDeDocumentos(
    IDbContextFactory<DocumentosDbContext> fabrica,
    IAlmacenDeArchivos almacen,
    OpcionesDeDocumentos opciones,
    TimeProvider reloj,
    IPublicaAuditoria? auditoria = null) : IServicioDeDocumentos
{
    private const int TamanoDeBloque = 81_920;

    private readonly IPublicaAuditoria registrador = auditoria ?? AuditoriaNula.Instancia;

    public async Task<Documento> SubirAsync(
        Guid subidoPor,
        string nombre,
        string tipo,
        Stream? contenido,
        CancellationToken cancelacion = default)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw ExcepcionDominio.Validacion(
                "documento.nombreRequerido", "El nombre del documento es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(tipo))
        {
            throw ExcepcionDominio.Validacion(
                "documento.tipoRequerido", "El tipo del documento es obligatorio.");
        }

        if (contenido is null)
        {
            // RD-07: la petición llegó sin archivo; se rechaza en control, no con
            // una NullReferenceException más abajo.
            throw ExcepcionDominio.Validacion(
                "documento.archivoAusente", "No se recibió ningún archivo.");
        }

        var bytes = await LeerConLimiteAsync(contenido, cancelacion);

        if (bytes.Length == 0)
        {
            throw ExcepcionDominio.Validacion(
                "documento.archivoVacio", "El archivo está vacío.");
        }

        var subidoEn = reloj.GetUtcNow();
        var documento = new Documento
        {
            Id = Guid.NewGuid(),
            Nombre = nombre.Trim(),
            Tipo = tipo.Trim(),
            TamanoEnBytes = bytes.Length,
            SubidoPorId = subidoPor,
            SubidoEn = subidoEn
        };

        await using (var destino = new MemoryStream(bytes, writable: false))
        {
            await almacen.GuardarAsync(documento.Id, destino, cancelacion);
        }

        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        db.Documentos.Add(documento);
        await db.SaveChangesAsync(cancelacion);

        await registrador.PublicarAsync(new EntradaAuditoria(
            subidoPor.ToString(),
            VocabularioDeAuditoria.DocumentoSubido,
            VocabularioDeAuditoria.Documento,
            documento.Id.ToString(),
            subidoEn,
            "null",
            ValoresDeAuditoria.Pares(
                ("Nombre", documento.Nombre),
                ("Tipo", documento.Tipo),
                ("TamanoEnBytes", documento.TamanoEnBytes),
                ("SubidoPor", subidoPor.ToString()))),
            cancelacion);

        return documento;
    }

    public async Task<IReadOnlyList<Documento>> ListarAsync(
        Guid solicitante,
        bool esAdministrador,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        // RF-DOC-02: sin eliminados (EliminadoEn == null) y, para quien no es
        // Administrador, sin ajenos.
        IQueryable<Documento> consulta = db.Documentos
            .AsNoTracking()
            .Where(d => d.EliminadoEn == null);

        if (!esAdministrador)
        {
            consulta = consulta.Where(d => d.SubidoPorId == solicitante);
        }

        return await consulta
            .OrderByDescending(d => d.SubidoEn)
            .ToListAsync(cancelacion);
    }

    public async Task<(Documento Documento, Stream Contenido)> DescargarAsync(
        Guid documentoId,
        Guid solicitante,
        bool esAdministrador,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var documento = await db.Documentos
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentoId, cancelacion);

        if (documento is null || documento.EliminadoEn is not null)
        {
            // Para quien consulta el listado, un documento eliminado ya no existe:
            // el mismo 404 que un id inventado (RF-DOC-04).
            throw ExcepcionDominio.NoEncontrado(
                "documento.noEncontrado", "El documento no existe.");
        }

        ExigirDueñoOAdministrador(documento, solicitante, esAdministrador);

        var contenido = await almacen.AbrirAsync(documento.Id, cancelacion);

        if (contenido is null)
        {
            // RD-07: el registro existe pero el archivo físico no. Se rechaza en
            // control, con un mensaje comprensible (RD-08), y la petición no
            // revienta con FileNotFoundException.
            throw ExcepcionDominio.NoEncontrado(
                "documento.archivoAusente", "El archivo del documento no está disponible.");
        }

        return (documento, contenido);
    }

    public async Task<Documento> EliminarAsync(
        Guid documentoId,
        Guid solicitante,
        bool esAdministrador,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var documento = await db.Documentos
            .FirstOrDefaultAsync(d => d.Id == documentoId, cancelacion);

        if (documento is null || documento.EliminadoEn is not null)
        {
            throw ExcepcionDominio.NoEncontrado(
                "documento.noEncontrado", "El documento no existe.");
        }

        ExigirDueñoOAdministrador(documento, solicitante, esAdministrador);

        // RF-DOC-04: eliminación lógica. Se marca y se guarda; la fila y el
        // archivo físico del almacén se conservan.
        var eliminadoEn = reloj.GetUtcNow();
        documento.EliminadoEn = eliminadoEn;
        await db.SaveChangesAsync(cancelacion);

        await registrador.PublicarAsync(new EntradaAuditoria(
            solicitante.ToString(),
            VocabularioDeAuditoria.DocumentoEliminado,
            VocabularioDeAuditoria.Documento,
            documento.Id.ToString(),
            eliminadoEn,
            ValoresDeAuditoria.Pares(
                ("Nombre", documento.Nombre),
                ("EliminadoEn", "null"),
                ("EliminadoPor", documento.SubidoPorId.ToString())),
            ValoresDeAuditoria.Pares(
                ("Nombre", documento.Nombre),
                ("EliminadoEn", eliminadoEn.ToString("O")),
                ("EliminadoPor", solicitante.ToString()),
                ("EsAdministrador", esAdministrador))),
            cancelacion);

        return documento;
    }

    /// <summary>
    /// La regla de RF-DOC-03, en un solo lugar: el dueño o un Administrador.
    /// La usan descargar y eliminar, porque compartir la regla es lo que evita
    /// que un documento se pueda borrar donde no se puede leer.
    /// </summary>
    private static void ExigirDueñoOAdministrador(Documento documento, Guid solicitante, bool esAdministrador)
    {
        if (documento.SubidoPorId != solicitante && !esAdministrador)
        {
            throw ExcepcionDominio.NoAutorizado(
                "documento.ajeno", "El documento pertenece a otro usuario.");
        }
    }

    /// <summary>
    /// Copia el contenido por bloques y corta en cuanto se pasa del máximo:
    /// un archivo enorme se rechaza apenas cruza el límite, sin llenar la
    /// memoria antes de poder responder (RD-07).
    /// </summary>
    private async Task<byte[]> LeerConLimiteAsync(Stream contenido, CancellationToken cancelacion)
    {
        using var copia = new MemoryStream();
        var bloque = new byte[TamanoDeBloque];

        while (true)
        {
            var leidos = await contenido.ReadAsync(bloque, cancelacion);
            if (leidos == 0)
            {
                break;
            }

            if (copia.Length + leidos > opciones.TamanoMaximoEnBytes)
            {
                throw ExcepcionDominio.Validacion(
                    "documento.excedeTamano",
                    $"El archivo supera el máximo de {opciones.TamanoMaximoEnBytes / (1024 * 1024)} MB.");
            }

            await copia.WriteAsync(bloque.AsMemory(0, leidos), cancelacion);
        }

        return copia.ToArray();
    }
}
