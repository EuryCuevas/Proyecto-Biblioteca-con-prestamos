using Biblioteca.Correo.Entidades;

namespace Biblioteca.Correo;

/// <summary>
/// Decisión pura sobre reintentos de entrega (RF-NOT-10). Vive fuera de
/// <c>SmtpEntregador</c> para poder comprobarse sin SMTP, sin base de datos y sin
/// red: la regla es la misma la ejecute el host, el enviador o una prueba.
/// </summary>
public static class PoliticaDeReintentos
{
    /// <summary>
    /// Indica si el intento que acaba de fallar agotó la serie. Un valor de
    /// configuración menor que uno se trata como uno: nunca se admiten cero
    /// intentos, porque eso dejaría la cola sin posibilidad de entrega.
    /// </summary>
    /// <param name="intentosTrasFallo">Número de intentos ya consumidos, incluido el que falló.</param>
    /// <param name="maximoIntentos">Límite declarado en <c>Correo__MaximoIntentos</c>.</param>
    public static bool Agotado(int intentosTrasFallo, int maximoIntentos)
        => intentosTrasFallo >= Math.Max(1, maximoIntentos);

    /// <summary>Estado que debe tomar la fila después de un fallo.</summary>
    public static EstadoCorreo EstadoTrasFallo(int intentosTrasFallo, int maximoIntentos)
        => Agotado(intentosTrasFallo, maximoIntentos)
            ? EstadoCorreo.Fallido
            : EstadoCorreo.Pendiente;

    /// <summary>
    /// Sólo lo pendiente se reclama. Enviado y Fallido son estados finales:
    /// reclamarlos de nuevo provocaría correos duplicados o un cuarto intento
    /// (RF-NOT-10, RF-NOT-12).
    /// </summary>
    public static bool PuedeEntregarse(EstadoCorreo estado)
        => estado == EstadoCorreo.Pendiente;
}
