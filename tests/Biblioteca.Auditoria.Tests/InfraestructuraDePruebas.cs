using Biblioteca.Nucleo.Notificacion;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Entidades;
using Biblioteca.Identidad.Persistencia;
using Biblioteca.Identidad.Sesiones;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Biblioteca.Auditoria.Tests;

/// <summary>
/// Piezas comunes de los escenarios de auditoría. Cada prueba crea su propia base
/// en memoria y su propio reloj falso: no comparten estado ni esperan minutos reales.
/// </summary>
internal static class InfraestructuraDePruebas
{
    public static DbContextOptions<T> Opciones<T>(string? nombre = null) where T : DbContext
        => new DbContextOptionsBuilder<T>()
            .UseInMemoryDatabase(nombre ?? Guid.NewGuid().ToString())
            .Options;

    public static FakeTimeProvider RelojFijo(DateTimeOffset instante)
    {
        var reloj = new FakeTimeProvider();
        reloj.SetUtcNow(instante);
        return reloj;
    }
}

internal sealed class Fabrica<T>(DbContextOptions<T> opciones) : IDbContextFactory<T>
    where T : DbContext
{
    public T CreateDbContext() => (T)Activator.CreateInstance(typeof(T), opciones)!;

    public Task<T> CreateDbContextAsync(CancellationToken cancelacion = default) =>
        Task.FromResult(CreateDbContext());
}

internal sealed class SesionesFalsas : IServicioDeSesiones
{
    public int Cerradas { get; private set; }

    public Task<string> EmitirAsync(Guid usuarioId, CancellationToken cancelacion = default) =>
        Task.FromResult("token-de-prueba");

    public Task<Sesion?> ResolverAsync(string token, CancellationToken cancelacion = default) =>
        Task.FromResult<Sesion?>(null);

    public Task CerrarAsync(string token, string motivo, CancellationToken cancelacion = default) =>
        Task.CompletedTask;

    public Task<int> CerrarTodasAsync(
        Guid usuarioId,
        string motivo,
        IdentidadDbContext? contexto = null,
        CancellationToken cancelacion = default)
    {
        Cerradas++;
        return Task.FromResult(1);
    }
}

internal sealed class EncoladorFalso : IEncolaCorreo
{
    public List<string> Cuerpos { get; } = [];

    public Task EncolarAsync(
        string destinatario,
        string asunto,
        string cuerpo,
        string? plantilla = null,
        string? datoPlantilla = null,
        CancellationToken cancelacion = default)
    {
        Cuerpos.Add(cuerpo);
        return Task.CompletedTask;
    }
}

internal static class AsercionesDeAuditoria
{
    /// <summary>
    /// RF-AUD-01: ninguno de los siete datos puede faltar, y los valores deben ser JSON.
    /// </summary>
    public static void ComprobarRegistroCompleto(RegistroAuditoria registro)
    {
        Assert.False(string.IsNullOrWhiteSpace(registro.UsuarioQueActuo));
        Assert.False(string.IsNullOrWhiteSpace(registro.Accion));
        Assert.False(string.IsNullOrWhiteSpace(registro.EntidadAfectada));
        Assert.False(string.IsNullOrWhiteSpace(registro.EntidadId));
        Assert.NotEqual(default, registro.FechaHora);
        Assert.False(string.IsNullOrWhiteSpace(registro.ValorAnterior));
        Assert.False(string.IsNullOrWhiteSpace(registro.ValorNuevo));
        Assert.True(
            registro.ValorAnterior == "null" || registro.ValorAnterior.StartsWith('{'),
            "El valor anterior debe ser JSON o el literal null.");
        Assert.True(
            registro.ValorNuevo == "null" || registro.ValorNuevo.StartsWith('{'),
            "El valor nuevo debe ser JSON o el literal null.");
    }

    /// <summary>
    /// RF-AUD-05: ni contraseñas, ni hashes, ni códigos en los valores expuestos.
    /// </summary>
    public static void ComprobarSinSecretos(
        IReadOnlyList<RegistroAuditoria> registros,
        params string[] secretos)
    {
        var todo = string.Join(
            "|",
            registros.Select(r => r.ValorAnterior + "|" + r.ValorNuevo));

        Assert.DoesNotContain("PasswordHash", todo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CodigoHash", todo, StringComparison.OrdinalIgnoreCase);

        foreach (var secreto in secretos.Where(s => !string.IsNullOrWhiteSpace(s)))
        {
            Assert.DoesNotContain(secreto, todo, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Extrae el código del cuerpo del correo para poder comprobar que no se filtró.
    /// </summary>
    public static string? CodigoDelCorreo(string cuerpo)
    {
        const string marca = "?codigo=";
        var indice = cuerpo.IndexOf(marca, StringComparison.Ordinal);
        if (indice < 0)
        {
            return null;
        }

        var resto = cuerpo[(indice + marca.Length)..];
        return resto.Split('\n', '\r', ' ', '"').FirstOrDefault();
    }

    public static Usuario NuevoUsuario(string correo, Rol rol = Rol.Estandar, bool activo = true)
        => new()
        {
            Id = Guid.NewGuid(),
            Nombre = "Usuario de prueba",
            Correo = correo,
            PasswordHash = "hash-inicial-de-prueba",
            Rol = rol,
            Activo = activo,
            CreadoEn = DateTimeOffset.Parse("2026-01-01T00:00:00Z"),
            PasswordCambiadoEn = DateTimeOffset.Parse("2026-01-01T00:00:00Z")
        };
}
