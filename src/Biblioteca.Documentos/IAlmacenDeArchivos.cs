namespace Biblioteca.Documentos;

/// <summary>
/// Puerto hacia el almacenamiento físico de los archivos.
///
/// La pieza decide QUÉ guardar y QUÉ recuperar; este puerto dice CÓMO se guardan
/// los bytes. Así el servicio de dominio no conoce ni rutas ni sistemas de
/// archivos (RD-02), y las pruebas pueden poner el almacén donde quieran (RD-12).
/// </summary>
public interface IAlmacenDeArchivos
{
    /// <summary>
    /// Guarda el contenido bajo la clave del documento. Si ya existiera un archivo
    /// con esa clave, falla: un documento nuevo es un Guid nuevo.
    /// </summary>
    Task GuardarAsync(Guid documentoId, Stream contenido, CancellationToken cancelacion = default);

    /// <summary>
    /// Abre el contenido del documento para lectura, o <see langword="null"/> si
    /// el archivo físico no existe. Devolver null —y no lanzar— deja que el
    /// servicio traduzca el caso a un rechazo controlado (RD-07).
    /// </summary>
    Task<Stream?> AbrirAsync(Guid documentoId, CancellationToken cancelacion = default);
}
