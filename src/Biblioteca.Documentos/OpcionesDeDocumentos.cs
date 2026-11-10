namespace Biblioteca.Documentos;

/// <summary>
/// Configuración del Manejador de documentos. Llega por variables de entorno
/// —<c>Documentos__RutaDeArchivos</c> y <c>Documentos__TamanoMaximoEnBytes</c>—
/// porque la carpeta donde viven los archivos es un dato de despliegue, no de
/// dominio (RD-10). Nunca se escribe en el repositorio.
/// </summary>
/// <remarks>
/// La ruta por defecto, «documentos», sirve para correr la API en local. En el
/// contenedor apunta a un volumen con nombre (RF-DOC-05), de modo que los
/// archivos sobreviven a destruir el contenedor.
/// </remarks>
public sealed class OpcionesDeDocumentos
{
    /// <summary>Límite por defecto: 25 MB por archivo.</summary>
    public const long TamanoMaximoPorDefecto = 25L * 1024 * 1024;

    /// <summary>
    /// Carpeta —absoluta o relativa al directorio de trabajo— donde se guardan
    /// los archivos físicos. Se crea si no existe.
    /// </summary>
    public string RutaDeArchivos { get; init; } = "documentos";

    /// <summary>Máximo en bytes aceptado por subida. Lo que lo excede se rechaza.</summary>
    public long TamanoMaximoEnBytes { get; init; } = TamanoMaximoPorDefecto;
}
