namespace Biblioteca.Auditoria;

/// <summary>
/// Fila inmutable del historial (RF-AUD-01). Sólo se inserta: la pieza no expone
/// operaciones de edición ni de borrado (RF-AUD-06).
/// </summary>
public sealed class RegistroAuditoria
{
    public Guid Id { get; set; }

    /// <summary>Identificador del usuario que ejecutó la acción.</summary>
    public string UsuarioQueActuo { get; set; } = string.Empty;

    /// <summary>Acción estable, por ejemplo <c>solicitud.aprobada</c>.</summary>
    public string Accion { get; set; } = string.Empty;

    /// <summary>Entidad afectada, por ejemplo <c>Documento</c>.</summary>
    public string EntidadAfectada { get; set; } = string.Empty;

    /// <summary>Identificador de la entidad afectada.</summary>
    public string EntidadId { get; set; } = string.Empty;

    /// <summary>Instante UTC en que ocurrió el cambio (RD-11).</summary>
    public DateTimeOffset FechaHora { get; set; }

    /// <summary>Estado previo, serializado de forma segura.</summary>
    public string ValorAnterior { get; set; } = "null";

    /// <summary>Estado posterior, serializado de forma segura.</summary>
    public string ValorNuevo { get; set; } = "null";
}
