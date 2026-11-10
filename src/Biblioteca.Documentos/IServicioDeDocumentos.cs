using Biblioteca.Documentos.Entidades;

namespace Biblioteca.Documentos;

/// <summary>
/// Contrato del Manejador de documentos: la pieza 3 del Core (RF-DOC-01..04).
///
/// Todas las operaciones parten de una sesión válida —el host no deja llegar
/// hasta aquí una petición sin autenticar— y reciben al solicitante y su rol
/// como datos, no como decisión: la regla «sólo el dueño o un Administrador»
/// vive en este servicio y se aplica aunque alguien invoque la operación por
/// fuera de la interfaz (RD-06).
/// </summary>
public interface IServicioDeDocumentos
{
    /// <summary>
    /// Sube un documento registrando nombre, tipo, tamaño, fecha y quién lo subió
    /// (RF-DOC-01). Un archivo ausente o vacío produce un rechazo controlado,
    /// no una excepción sin manejar (RD-07).
    /// </summary>
    Task<Documento> SubirAsync(
        Guid subidoPor,
        string nombre,
        string tipo,
        Stream? contenido,
        CancellationToken cancelacion = default);

    /// <summary>
    /// Lista los documentos que el usuario tiene permitido ver (RF-DOC-02):
    /// sin eliminados; los ajenos, sólo para el Administrador.
    /// </summary>
    Task<IReadOnlyList<Documento>> ListarAsync(
        Guid solicitante,
        bool esAdministrador,
        CancellationToken cancelacion = default);

    /// <summary>
    /// Descarga un documento (RF-DOC-03): sólo el dueño o un Administrador lo
    /// logran; cualquier otro usuario recibe un rechazo.
    /// </summary>
    Task<(Documento Documento, Stream Contenido)> DescargarAsync(
        Guid documentoId,
        Guid solicitante,
        bool esAdministrador,
        CancellationToken cancelacion = default);

    /// <summary>
    /// Elimina un documento de forma lógica, no física (RF-DOC-04): deja de
    /// aparecer en el listado, pero el registro y el archivo siguen existiendo
    /// en el almacenamiento.
    /// </summary>
    Task<Documento> EliminarAsync(
        Guid documentoId,
        Guid solicitante,
        bool esAdministrador,
        CancellationToken cancelacion = default);
}
