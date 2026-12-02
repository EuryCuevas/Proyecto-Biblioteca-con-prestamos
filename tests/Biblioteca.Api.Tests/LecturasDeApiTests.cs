using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Correo.Entidades;
using Biblioteca.Correo.Persistencia;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Entidades;
using Biblioteca.Identidad.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Biblioteca.Api.Tests;

/// <summary>
/// Lecturas HTTP que consume el frontend: catálogo, socio propio y préstamos.
/// Hablan contra la aplicación real y usan la base de datos configurada para la
/// suite de API, así que también detectan una consulta que LINQ no puede traducir
/// a SQL.
/// </summary>
public class LecturasDeApiTests : IClassFixture<FabricaDeAplicacionDePrueba>
{
    private const string Contrasena = "Biblioteca2026";

    private readonly WebApplicationFactory<Program> _app;

    public LecturasDeApiTests(FabricaDeAplicacionDePrueba app) => _app = app;

    [Fact]
    public async Task Sin_sesion_las_lecturas_nuevas_se_rechazan()
    {
        var cliente = _app.CreateClient();

        foreach (var ruta in new[]
        {
            "/catalogo/recursos",
            "/prestamos",
            "/prestamos/mios",
            "/socios",
            "/socios/mio"
        })
        {
            var respuesta = await cliente.GetAsync(ruta);
            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }
    }

    [Fact]
    public async Task El_estandar_ve_catalogo_su_socio_y_sus_prestamos_pero_no_la_bandeja_administrativa()
    {
        // Preparar: usuario estándar, recurso y ejemplar libres.
        var (correo, usuarioId) = await CrearUsuarioAsync(Rol.Estandar);
        var (recursoId, ejemplarId) = await CrearRecursoConEjemplarAsync("Clean Architecture");
        var cliente = await ClienteAutenticadoAsync(correo);

        // Actuar 1: lecturas permitidas para el rol Estándar.
        var socio = await cliente.GetAsync("/socios/mio");
        var catalogo = await cliente.GetAsync("/catalogo/recursos");
        var ejemplares = await cliente.GetAsync($"/catalogo/recursos/{recursoId}/ejemplares");
        var mios = await cliente.GetAsync("/prestamos/mios");

        // Verificar 1: el socio se creó al iniciar sesión con el id del usuario y
        // el catálogo trae la copia disponible.
        Assert.Equal(HttpStatusCode.OK, socio.StatusCode);
        using (var cuerpo = JsonDocument.Parse(await socio.Content.ReadAsStringAsync()))
        {
            Assert.Equal(usuarioId, cuerpo.RootElement.GetProperty("id").GetGuid());
            Assert.Equal(usuarioId, cuerpo.RootElement.GetProperty("usuarioId").GetGuid());
        }

        Assert.Equal(HttpStatusCode.OK, catalogo.StatusCode);
        Assert.Contains(recursoId.ToString(), await catalogo.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, ejemplares.StatusCode);
        Assert.Contains(ejemplarId.ToString(), await ejemplares.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, mios.StatusCode);

        // Actuar 2: rutas reservadas al Administrador.
        var todos = await cliente.GetAsync("/prestamos");
        var socios = await cliente.GetAsync("/socios");

        // Verificar 2: 403 es "sé quién eres, pero no puedes".
        Assert.Equal(HttpStatusCode.Forbidden, todos.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, socios.StatusCode);
    }

    [Fact]
    public async Task El_administrador_lista_prestamos_y_filtra_por_estado()
    {
        // Preparar: un socio con un préstamo activo y un Administrador.
        var (correo, usuarioId) = await CrearUsuarioAsync(Rol.Estandar);
        var (_, ejemplarId) = await CrearRecursoConEjemplarAsync("Refactoring");
        var prestamoId = Guid.NewGuid();

        // Abrir sesión primero crea la inscripción de socio que exige la FK.
        var cliente = await ClienteAutenticadoAsync(correo);

        var fabrica = _app.Services.GetRequiredService<IDbContextFactory<BibliotecaDbContext>>();
        await using (var db = await fabrica.CreateDbContextAsync())
        {
            db.Prestamos.Add(new Prestamo
            {
                Id = prestamoId,
                SocioId = usuarioId,
                EjemplarId = ejemplarId,
                Estado = EstadoPrestamo.Activo,
                SolicitadoEn = DateTimeOffset.UtcNow.AddDays(-1),
                EntregadoEn = DateTimeOffset.UtcNow.AddDays(-1),
                FechaLimite = DateTimeOffset.UtcNow.AddDays(6)
            });
            await db.SaveChangesAsync();
        }

        var mios = await cliente.GetAsync("/prestamos/mios");

        Assert.Equal(HttpStatusCode.OK, mios.StatusCode);
        Assert.Contains(prestamoId.ToString(), await mios.Content.ReadAsStringAsync());

        var (correoAdmin, _) = await CrearUsuarioAsync(Rol.Administrador);
        var clienteAdmin = await ClienteAutenticadoAsync(correoAdmin);

        var activos = await clienteAdmin.GetAsync("/prestamos?estado=Activo");
        var socios = await clienteAdmin.GetAsync("/socios");

        Assert.Equal(HttpStatusCode.OK, activos.StatusCode);
        Assert.Contains(prestamoId.ToString(), await activos.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, socios.StatusCode);
    }

    [Fact]
    public async Task La_cola_de_correo_expone_el_contrato_enviadoEn()
    {
        // El criterio Q-04 fija «enviadoEn» como nombre público. La entidad lo llama
        // FechaEnvio por razones de persistencia; el host lo proyecta y no se filtra
        // el nombre interno a la respuesta.
        var (correoAdmin, _) = await CrearUsuarioAsync(Rol.Administrador);
        var cliente = await ClienteAutenticadoAsync(correoAdmin);
        var marcador = $"cola-{Guid.NewGuid():N}@ejemplo.com";

        var fabrica = _app.Services.GetRequiredService<IDbContextFactory<CorreoDbContext>>();
        await using (var db = await fabrica.CreateDbContextAsync())
        {
            db.CorreosEnCola.Add(new CorreoEnCola
            {
                Destinatario = marcador,
                Asunto = "Asunto de prueba",
                Cuerpo = "Cuerpo de prueba",
                Estado = EstadoCorreo.Pendiente,
                Intentos = 0,
                CreadoEn = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var respuesta = await cliente.GetAsync("/correo/cola?cantidad=100");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var cuerpo = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var fila = cuerpo.RootElement
            .EnumerateArray()
            .FirstOrDefault(e => e.GetProperty("destinatario").GetString() == marcador);

        Assert.NotEqual(JsonValueKind.Undefined, fila.ValueKind);
        Assert.True(fila.TryGetProperty("enviadoEn", out var enviadoEn));
        Assert.Equal(JsonValueKind.Null, enviadoEn.ValueKind);
        Assert.False(fila.TryGetProperty("fechaEnvio", out _));
        Assert.Equal("Pendiente", fila.GetProperty("estado").GetString());
        Assert.Equal(0, fila.GetProperty("intentos").GetInt32());
        Assert.True(fila.TryGetProperty("creadoEn", out _));
        Assert.True(fila.TryGetProperty("ultimoError", out _));
    }

    // ---------------------------------------------------------------------------------------
    // Utilidades
    // ---------------------------------------------------------------------------------------

    private async Task<(string Correo, Guid UsuarioId)> CrearUsuarioAsync(Rol rol)
    {
        var correo = $"lecturas-{Guid.NewGuid():N}@ejemplo.com";
        var fabrica = _app.Services.GetRequiredService<IDbContextFactory<IdentidadDbContext>>();
        await using var db = await fabrica.CreateDbContextAsync();

        var usuario = new Usuario
        {
            Nombre = "Ana Ruiz",
            Correo = correo,
            Activo = true,
            Rol = rol,
            CreadoEn = DateTimeOffset.UtcNow
        };
        usuario.PasswordHash = new PasswordHasher<Usuario>().HashPassword(usuario, Contrasena);

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        return (correo, usuario.Id);
    }

    private async Task<(Guid RecursoId, Guid EjemplarId)> CrearRecursoConEjemplarAsync(string titulo)
    {
        var recurso = new Recurso
        {
            Titulo = titulo,
            Autor = "Autor de prueba",
            Genero = "Pruebas",
            Activo = true,
            CostoReposicionUsd = 25m
        };
        var ejemplar = new Ejemplar
        {
            RecursoId = recurso.Id,
            Codigo = $"EJ-{Guid.NewGuid():N}"[..12],
            IngresadoEn = DateTimeOffset.UtcNow
        };

        var fabrica = _app.Services.GetRequiredService<IDbContextFactory<BibliotecaDbContext>>();
        await using var db = await fabrica.CreateDbContextAsync();
        db.Recursos.Add(recurso);
        db.Ejemplares.Add(ejemplar);
        await db.SaveChangesAsync();

        return (recurso.Id, ejemplar.Id);
    }

    private async Task<HttpClient> ClienteAutenticadoAsync(string correo)
    {
        var respuesta = await _app.CreateClient().PostAsJsonAsync("/sesion/iniciar", new
        {
            correo,
            contrasena = Contrasena
        });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        using var cuerpo = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var cliente = _app.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            cuerpo.RootElement.GetProperty("token").GetString());

        return cliente;
    }
}
