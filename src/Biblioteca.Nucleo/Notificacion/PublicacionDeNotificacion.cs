namespace Biblioteca.Nucleo.Notificacion;

/// <summary>
/// Contenido de una notificación que una pieza publica, sin saber quién la entrega
/// ni por qué canales. Vive en el núcleo para que Gestión de Permisos y Préstamos
/// dependan de un puerto y no de la pieza que lo resuelve (RF-NOT-01..07).
/// </summary>
/// <param name="DestinatarioId">Usuario que debe recibirla.</param>
/// <param name="Tipo">Identificador estable del evento, p. ej. <c>solicitud.aprobada</c>.</param>
/// <param name="Titulo">Título corto; también sirve como asunto del correo.</param>
/// <param name="Cuerpo">Texto visible dentro del sistema y en el correo.</param>
/// <param name="ReferenciaId">Identificador de la entidad que originó el evento, si aplica.</param>
public sealed record DatosDeNotificacion(
    Guid DestinatarioId,
    string Tipo,
    string Titulo,
    string Cuerpo,
    Guid? ReferenciaId = null);

/// <summary>
/// Puerto de publicación de notificaciones. La pieza <c>Biblioteca.Notificaciones</c>
/// lo implementa: guarda la bandeja interna y encola el correo salvo que el
/// destinatario haya desactivado ese canal.
/// </summary>
public interface IPublicaNotificacion
{
    /// <summary>Publica una notificación para un usuario concreto.</summary>
    Task PublicarAsync(DatosDeNotificacion datos, CancellationToken cancelacion = default);

    /// <summary>
    /// Publica una notificación para TODOS los Administradores activos. La resolución
    /// de quiénes son esos Administradores es responsabilidad de la implementación,
    /// no de la pieza que origina el evento (RF-NOT-01).
    /// </summary>
    Task PublicarAdministradoresAsync(
        string tipo,
        string titulo,
        string cuerpo,
        Guid? referenciaId = null,
        CancellationToken cancelacion = default);
}

/// <summary>
/// Implementación neutra del puerto. Permite que las piezas existentes se
/// construyan en pruebas antiguas sin configurar notificaciones: no guarda nada,
/// no encola nada y no cambia ninguna regla de negocio.
/// </summary>
public sealed class SumideroDeNotificacion : IPublicaNotificacion
{
    /// <summary>Única instancia, sin estado.</summary>
    public static SumideroDeNotificacion Instancia { get; } = new();

    private SumideroDeNotificacion()
    {
    }

    public Task PublicarAsync(DatosDeNotificacion datos, CancellationToken cancelacion = default)
        => Task.CompletedTask;

    public Task PublicarAdministradoresAsync(
        string tipo,
        string titulo,
        string cuerpo,
        Guid? referenciaId = null,
        CancellationToken cancelacion = default)
        => Task.CompletedTask;
}
