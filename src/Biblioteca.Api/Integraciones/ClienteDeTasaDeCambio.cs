using System.Text.Json;
using System.Text.Json.Serialization;
using Biblioteca.Biblioteca.Prestamos;

namespace Biblioteca.Api.Integraciones;

/// <summary>
/// Cliente de la API externa de tasas de cambio (ExchangeRate-API, v6).
///
/// Es infraestructura, por eso vive en el host y no en el módulo de negocio
/// (RD-02): el dominio sólo conoce <see cref="IProveedorDeTasaDeCambio"/>.
///
/// La clave NUNCA está en el código ni en el repositorio: llega por la
/// variable de entorno <c>ApiTasaDeCambio__Clave</c>, que el contenedor recibe
/// desde el archivo <c>.env</c> no versionado (RD-10). Sin clave, o con la API
/// caída, lenta o con una respuesta ilegible, devuelve <see langword="null"/>:
/// el dominio traduce ese caso a un rechazo controlado y el resto del proyecto
/// sigue funcionando (RD-07, RD-08).
/// </summary>
/// <remarks>
/// La clave viaja en la ruta —así la pide esta API—, por eso este cliente no
/// registra nunca la URL de la petición: una traza con la URL llevaría la clave
/// dentro (RD-08).
/// </remarks>
public sealed class ClienteDeTasaDeCambio(
    IHttpClientFactory fabricaHttp,
    string clave,
    string urlBase) : IProveedorDeTasaDeCambio
{
    public const string UrlPorDefecto = "https://v6.exchangerate-api.com/v6";

    public async Task<TasaDeCambio?> ObtenerAsync(
        string monedaBase,
        string monedaDestino,
        CancellationToken cancelacion = default)
    {
        if (string.IsNullOrWhiteSpace(clave))
        {
            // RD-10: sin la variable de entorno no hay consulta que hacer.
            return null;
        }

        try
        {
            var cliente = fabricaHttp.CreateClient("tasas");

            using var respuesta = await cliente.GetAsync(
                $"{urlBase.TrimEnd('/')}/{clave}/latest/{monedaBase.ToUpperInvariant()}",
                cancelacion);

            if (!respuesta.IsSuccessStatusCode)
            {
                return null;
            }

            await using var flujo = await respuesta.Content.ReadAsStreamAsync(cancelacion);
            var datos = await JsonSerializer.DeserializeAsync<RespuestaDeTasa>(flujo, cancellationToken: cancelacion);

            if (datos?.Resultado != "success" || datos.Tasas is null)
            {
                return null;
            }

            if (!datos.Tasas.TryGetValue(monedaDestino.ToUpperInvariant(), out var valor) || valor <= 0)
            {
                return null;
            }

            return new TasaDeCambio(valor, DateTimeOffset.FromUnixTimeSeconds(datos.FechaUnix));
        }
        catch (Exception excepcion)
            when (excepcion is HttpRequestException or TaskCanceledException or TimeoutException or JsonException)
        {
            // API caída, tiempo agotado o cuerpo ilegible. Si la petición misma
            // fue cancelada por el llamador, se respeta la cancelación.
            if (cancelacion.IsCancellationRequested)
            {
                throw;
            }

            return null;
        }
    }

    /// <summary>Forma de la respuesta de ExchangeRate-API v6. Sólo lo que se usa.</summary>
    private sealed class RespuestaDeTasa
    {
        [JsonPropertyName("result")]
        public string? Resultado { get; set; }

        [JsonPropertyName("time_last_update_unix")]
        public long FechaUnix { get; set; }

        [JsonPropertyName("conversion_rates")]
        public Dictionary<string, decimal>? Tasas { get; set; }
    }
}
