namespace Biblioteca.Biblioteca.Prestamos;

/// <summary>Una tasa de cambio obtenida de un proveedor externo.</summary>
/// <param name="Valor">Cuántas unidades de la moneda destino vale una de la base.</param>
/// <param name="Fecha">Instante en que el proveedor actualizó la tasa por última vez.</param>
public sealed record TasaDeCambio(decimal Valor, DateTimeOffset Fecha);

/// <summary>
/// Puerto hacia el proveedor de tasas de cambio (API externa).
///
/// El módulo de negocio calcula la multa del préstamo perdido con la tasa del
/// día, así que depende de este puerto y no de un cliente HTTP concreto: el
/// proveedor es infraestructura y vive en el host (RD-02), y las pruebas pueden
/// sustituirlo sin red (RD-12).
/// </summary>
/// <remarks>
/// El contrato devuelve <see langword="null"/> cuando la tasa NO está
/// disponible —clave sin definir, API caída, respuesta ilegible— en lugar de
/// lanzar: así el dominio traduce el caso a un rechazo controlado con un
/// mensaje comprensible (RD-07, RD-08), y el resto del proyecto sigue
/// funcionando.
/// </remarks>
public interface IProveedorDeTasaDeCambio
{
    /// <summary>
    /// Obtiene la tasa de cambio entre dos monedas, o <see langword="null"/> si
    /// el proveedor no está disponible.
    /// </summary>
    Task<TasaDeCambio?> ObtenerAsync(
        string monedaBase,
        string monedaDestino,
        CancellationToken cancelacion = default);
}
