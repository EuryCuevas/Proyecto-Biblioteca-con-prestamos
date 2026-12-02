using System.Net;
using System.Text;
using Biblioteca.Api.Integraciones;

namespace Biblioteca.Api.Tests;

/// <summary>
/// La respuesta real de ExchangeRate-API v6 trae la tabla de tasas en
/// <c>conversion_rates</c>, no en <c>rates</c>. Si el nombre se equivoca, el
/// diccionario queda nulo y la multa responde <c>prestamo.tasaNoDisponible</c>
/// aunque la clave y el servicio externo funcionen.
/// </summary>
public class ClienteDeTasaDeCambioTests
{
    [Fact]
    public async Task Lee_la_tabla_conversion_rates_de_la_respuesta_v6()
    {
        const string cuerpo = """
            {
              "result": "success",
              "time_last_update_unix": 1796169601,
              "conversion_rates": {
                "USD": 1,
                "DOP": 60.5223
              }
            }
            """;

        var cliente = new ClienteDeTasaDeCambio(
            new FabricaDeHttpFalsa(new ManejadorFalso(cuerpo)),
            "clave-de-prueba",
            "https://example.test/v6");

        var tasa = await cliente.ObtenerAsync("USD", "DOP");

        Assert.NotNull(tasa);
        Assert.Equal(60.5223m, tasa.Valor);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1796169601), tasa.Fecha);
    }

    private sealed class FabricaDeHttpFalsa(HttpMessageHandler manejador) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(manejador, disposeHandler: false);
    }

    private sealed class ManejadorFalso(string cuerpo) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(cuerpo, Encoding.UTF8, "application/json")
            });
    }
}
