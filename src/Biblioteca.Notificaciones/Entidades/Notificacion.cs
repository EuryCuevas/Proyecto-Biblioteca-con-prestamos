namespace Biblioteca.Notificaciones.Entidades;

/// <summary>
/// Notificación interna de un usuario (RF-NOT-04, RF-NOT-06). Es la bandeja que
/// permanece aunque el destinatario desactive el canal de correo (RF-NOT-07).
/// </summary>
public sealed class Notificacion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Dueño de la notificación. Nadie más puede listarla ni marcarla.</summary>
    public Guid UsuarioId { get; set; }

    /// <summary>Evento que la originó, p. ej. <c>solicitud.aprobada</c>.</summary>
    public string Tipo { get; set; } = string.Empty;

    public string Titulo { get; set; } = string.Empty;

    public string Cuerpo { get; set; } = string.Empty;

    public bool Leida { get; set; }

    public DateTimeOffset CreadaEn { get; set; }

    public DateTimeOffset? LeidaEn { get; set; }

    /// <summary>Solicitud, préstamo u otra entidad que disparó el evento.</summary>
    public Guid? ReferenciaId { get; set; }
}
