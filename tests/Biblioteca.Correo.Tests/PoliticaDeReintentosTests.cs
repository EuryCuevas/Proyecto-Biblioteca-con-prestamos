using Biblioteca.Correo.Entidades;

namespace Biblioteca.Correo.Tests;

/// <summary>
/// Regla de reintentos de la cola (RF-NOT-10, RF-NOT-12) probada sin SMTP, sin base
/// y sin red: es una decisión pura y por eso se comprueba directamente.
/// </summary>
public sealed class PoliticaDeReintentosTests
{
    [Theory]
    [InlineData(1, 3, EstadoCorreo.Pendiente)]
    [InlineData(2, 3, EstadoCorreo.Pendiente)]
    [InlineData(3, 3, EstadoCorreo.Fallido)]
    [InlineData(4, 3, EstadoCorreo.Fallido)]
    public void EstadoTrasFallo_respeta_el_tope_declarado(
        int intentosTrasFallo,
        int maximoIntentos,
        EstadoCorreo esperado)
    {
        Assert.Equal(esperado, PoliticaDeReintentos.EstadoTrasFallo(intentosTrasFallo, maximoIntentos));
    }

    [Fact]
    public void Un_tope_invalido_no_deja_la_cola_sin_intentos()
    {
        // Cero o negativo se normalizan a uno: siempre existe el primer intento.
        Assert.True(PoliticaDeReintentos.Agotado(1, 0));
        Assert.True(PoliticaDeReintentos.Agotado(1, -5));
        Assert.Equal(EstadoCorreo.Fallido, PoliticaDeReintentos.EstadoTrasFallo(1, 0));
    }

    [Theory]
    [InlineData(EstadoCorreo.Pendiente, true)]
    [InlineData(EstadoCorreo.Enviando, false)]
    [InlineData(EstadoCorreo.Enviado, false)]
    [InlineData(EstadoCorreo.Fallido, false)]
    public void Solo_lo_pendiente_puede_reclamarse(EstadoCorreo estado, bool esperado)
    {
        Assert.Equal(esperado, PoliticaDeReintentos.PuedeEntregarse(estado));
    }
}
