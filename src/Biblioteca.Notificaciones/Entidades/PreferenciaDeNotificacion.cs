namespace Biblioteca.Notificaciones.Entidades;

/// <summary>
/// Preferencia de canal por usuario (RF-NOT-07). Sin fila, el canal de correo está
/// activo: desactivarlo crea la fila con <see cref="CorreoActivo"/> a falso y la
/// bandeja interna sigue funcionando igual.
/// </summary>
public sealed class PreferenciaDeNotificacion
{
    public Guid UsuarioId { get; set; }

    public bool CorreoActivo { get; set; } = true;

    public DateTimeOffset? ActualizadaEn { get; set; }
}
