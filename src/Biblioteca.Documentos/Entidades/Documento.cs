namespace Biblioteca.Documentos.Entidades;

/// <summary>
/// Documento subido por un usuario: la pieza 3 del Core (RF-DOC-01).
///
/// El registro guarda nombre, tipo, tamaño, fecha de subida y quién lo subió,
/// porque RF-DOC-01 exige que los cinco datos queden consultables juntos.
/// El contenido físico del archivo NO está aquí: vive en el almacén de archivos,
/// bajo la clave <see cref="Id"/>. Esta fila es el registro; el almacén, el bytes.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="SubidoPorId"/> es un Guid sin clave foránea hacia la pieza de
/// identidad: cada pieza es dueña de sus tablas y ninguna referencia las de otra
/// (RD-01, RD-03). Es el mismo trato que recibe <c>Permiso.UsuarioId</c>.
/// </para>
/// <para>
/// <see cref="EliminadoEn"/> implementa la eliminación lógica de RF-DOC-04: un
/// documento eliminado deja de aparecer en el listado, pero la fila y el archivo
/// físico siguen existiendo en el almacenamiento. No hay borrado físico.
/// </para>
/// </remarks>
public sealed class Documento
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Nombre con el que se subió, por ejemplo «acta.pdf».</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Tipo MIME declarado en la subida, por ejemplo «application/pdf».</summary>
    public string Tipo { get; set; } = string.Empty;

    /// <summary>Tamaño del contenido en bytes, tal como quedó almacenado.</summary>
    public long TamanoEnBytes { get; set; }

    /// <summary>Instante UTC de la subida.</summary>
    public DateTimeOffset SubidoEn { get; set; }

    /// <summary>Usuario que subió el documento: su dueño.</summary>
    public Guid SubidoPorId { get; set; }

    /// <summary>
    /// Instante UTC de la eliminación lógica, o <see langword="null"/> mientras el
    /// documento está vivo. Un valor distinto de null lo saca del listado, pero ni
    /// esta fila ni el archivo físico se destruyen (RF-DOC-04).
    /// </summary>
    public DateTimeOffset? EliminadoEn { get; set; }
}
