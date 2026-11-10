namespace Biblioteca.Documentos;

/// <summary>
/// Almacén de archivos en disco, la implementación real de <see cref="IAlmacenDeArchivos"/>.
///
/// Cada documento vive en un archivo plano nombrado por su Guid, dentro de la
/// carpeta configurada (<see cref="OpcionesDeDocumentos.RutaDeArchivos"/>). En el
/// contenedor esa carpeta es un volumen con nombre, fuera de la imagen: destruir
/// el contenedor no destruye los documentos (RF-DOC-05).
/// </summary>
/// <remarks>
/// El nombre original del archivo viaja en la fila de la base de datos, no aquí:
/// el sistema de archivos nunca tiene que lidiar con nombres exóticos ni
/// colisiones. La eliminación lógica (RF-DOC-04) no toca este almacén: el archivo
/// físico se conserva.
/// </remarks>
public sealed class AlmacenDeArchivosEnDisco(OpcionesDeDocumentos opciones) : IAlmacenDeArchivos
{
    private string RutaDe(Guid documentoId) =>
        Path.Combine(opciones.RutaDeArchivos, $"{documentoId:N}.bin");

    public async Task GuardarAsync(Guid documentoId, Stream contenido, CancellationToken cancelacion = default)
    {
        Directory.CreateDirectory(opciones.RutaDeArchivos);

        await using var destino = new FileStream(
            RutaDe(documentoId),
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81_920,
            useAsync: true);

        await contenido.CopyToAsync(destino, cancelacion);
    }

    public Task<Stream?> AbrirAsync(Guid documentoId, CancellationToken cancelacion = default)
    {
        var ruta = RutaDe(documentoId);

        if (!File.Exists(ruta))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream contenido = new FileStream(
            ruta,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81_920,
            useAsync: true);

        return Task.FromResult<Stream?>(contenido);
    }
}
