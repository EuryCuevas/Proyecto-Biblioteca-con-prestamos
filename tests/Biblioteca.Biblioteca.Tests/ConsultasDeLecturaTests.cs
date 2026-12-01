using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Biblioteca.Tests;

/// <summary>
/// Lecturas que necesita el frontend: catálogo con disponibilidad, préstamos
/// propios y administrativos, y creación perezosa de la inscripción de socio.
///
/// Se usan bases InMemory separadas por prueba y la fábrica crea un contexto
/// nuevo por llamada, como hace el host.
/// </summary>
public class ConsultasDeLecturaTests
{
    [Fact]
    public async Task Asegurar_crea_el_socio_una_sola_vez_y_usa_el_id_del_usuario()
    {
        // Preparar
        var opciones = Opciones("socios-idempotente");
        var usuarioId = Guid.NewGuid();
        var servicio = new ServicioDeSocios(new FabricaBib(opciones));

        // Actuar: dos aperturas de sesión seguidas del mismo usuario.
        var primero = await servicio.AsegurarAsync(usuarioId);
        var segundo = await servicio.AsegurarAsync(usuarioId);

        // Verificar: mismo socio, identificador de usuario compartido y una fila.
        Assert.Equal(usuarioId, primero.Id);
        Assert.Equal(usuarioId, primero.UsuarioId);
        Assert.Equal(primero, segundo);
        Assert.StartsWith("SOC-", primero.NumeroSocio, StringComparison.Ordinal);
        await using var db = new BibliotecaDbContext(opciones);
        Assert.Equal(1, await db.Socios.CountAsync());
    }

    [Fact]
    public async Task Obtener_por_usuario_devuelve_null_cuando_no_hay_socio()
    {
        var opciones = Opciones("socios-inexistente");
        var servicio = new ServicioDeSocios(new FabricaBib(opciones));

        var socio = await servicio.ObtenerPorUsuarioAsync(Guid.NewGuid());

        Assert.Null(socio);
    }

    [Fact]
    public async Task Catalogo_calcula_disponibilidad_y_aplica_busqueda_y_filtro()
    {
        // Preparar: A tiene dos copias y una prestada; B tiene una copia prestada;
        // C está retirado y no debe aparecer.
        var opciones = Opciones("catalogo");
        var ahora = new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
        var socio1 = Guid.NewGuid();
        var socio2 = Guid.NewGuid();
        var recursoA = Guid.NewGuid();
        var recursoB = Guid.NewGuid();
        var recursoC = Guid.NewGuid();
        var ejemplarA1 = Guid.NewGuid();
        var ejemplarA2 = Guid.NewGuid();
        var ejemplarB1 = Guid.NewGuid();
        var ejemplarC1 = Guid.NewGuid();

        await using (var db = new BibliotecaDbContext(opciones))
        {
            db.Socios.AddRange(
                new Socio
                {
                    Id = socio1,
                    UsuarioId = socio1,
                    NumeroSocio = "SOC-A",
                    AltaEn = ahora
                },
                new Socio
                {
                    Id = socio2,
                    UsuarioId = socio2,
                    NumeroSocio = "SOC-B",
                    AltaEn = ahora
                });

            db.Recursos.AddRange(
                new Recurso
                {
                    Id = recursoA,
                    Titulo = "Clean Architecture",
                    Autor = "Robert C. Martin",
                    Genero = "Ingeniería",
                    Activo = true,
                    CostoReposicionUsd = 35m
                },
                new Recurso
                {
                    Id = recursoB,
                    Titulo = "Refactoring",
                    Autor = "Martin Fowler",
                    Genero = "Ingeniería",
                    Activo = true,
                    CostoReposicionUsd = 40m
                },
                new Recurso
                {
                    Id = recursoC,
                    Titulo = "Fuera de catálogo",
                    Autor = "Nadie",
                    Activo = false,
                    CostoReposicionUsd = 10m
                });

            db.Ejemplares.AddRange(
                new Ejemplar
                {
                    Id = ejemplarA1,
                    RecursoId = recursoA,
                    Codigo = "A-1",
                    IngresadoEn = ahora
                },
                new Ejemplar
                {
                    Id = ejemplarA2,
                    RecursoId = recursoA,
                    Codigo = "A-2",
                    IngresadoEn = ahora
                },
                new Ejemplar
                {
                    Id = ejemplarB1,
                    RecursoId = recursoB,
                    Codigo = "B-1",
                    IngresadoEn = ahora
                },
                new Ejemplar
                {
                    Id = ejemplarC1,
                    RecursoId = recursoC,
                    Codigo = "C-1",
                    IngresadoEn = ahora
                });

            db.Prestamos.AddRange(
                new Prestamo
                {
                    SocioId = socio1,
                    EjemplarId = ejemplarA1,
                    Estado = EstadoPrestamo.Activo,
                    SolicitadoEn = ahora.AddDays(-2),
                    EntregadoEn = ahora.AddDays(-2),
                    FechaLimite = ahora.AddDays(5)
                },
                new Prestamo
                {
                    SocioId = socio2,
                    EjemplarId = ejemplarB1,
                    Estado = EstadoPrestamo.Solicitado,
                    SolicitadoEn = ahora.AddDays(-1)
                },
                new Prestamo
                {
                    SocioId = socio1,
                    EjemplarId = ejemplarA2,
                    Estado = EstadoPrestamo.Devuelto,
                    SolicitadoEn = ahora.AddDays(-10),
                    EntregadoEn = ahora.AddDays(-10),
                    ResueltoEn = ahora.AddDays(-2),
                    FechaLimite = ahora.AddDays(-3)
                });

            await db.SaveChangesAsync();
        }

        var servicio = new ServicioDeCatalogo(new FabricaBib(opciones));

        // Actuar
        var todos = await servicio.ListarRecursosAsync();
        var soloDisponibles = await servicio.ListarRecursosAsync(soloDisponibles: true);
        var busqueda = await servicio.ListarRecursosAsync(texto: "Clean");

        // Verificar: C no aparece, A cuenta 2 copias con 1 libre y B 1 con 0.
        Assert.Equal(2, todos.Count);
        var a = Assert.Single(todos, r => r.Id == recursoA);
        Assert.Equal(2, a.EjemplaresTotales);
        Assert.Equal(1, a.EjemplaresDisponibles);
        var b = Assert.Single(todos, r => r.Id == recursoB);
        Assert.Equal(1, b.EjemplaresTotales);
        Assert.Equal(0, b.EjemplaresDisponibles);

        Assert.Single(soloDisponibles);
        Assert.Equal(recursoA, soloDisponibles[0].Id);

        Assert.Single(busqueda);
        Assert.Equal(recursoA, busqueda[0].Id);
    }

    [Fact]
    public async Task Catalogo_lista_ejemplares_y_rechaza_un_recurso_inexistente()
    {
        // Preparar
        var opciones = Opciones("catalogo-ejemplares");
        var ahora = new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
        var socio = Guid.NewGuid();
        var recurso = Guid.NewGuid();
        var libre = Guid.NewGuid();
        var prestado = Guid.NewGuid();
        var retirado = Guid.NewGuid();

        await using (var db = new BibliotecaDbContext(opciones))
        {
            db.Socios.Add(new Socio
            {
                Id = socio,
                UsuarioId = socio,
                NumeroSocio = "SOC-E",
                AltaEn = ahora
            });
            db.Recursos.Add(new Recurso
            {
                Id = recurso,
                Titulo = "Diseño de datos",
                Autor = "Autor",
                Activo = true,
                CostoReposicionUsd = 20m
            });
            db.Ejemplares.AddRange(
                new Ejemplar
                {
                    Id = libre,
                    RecursoId = recurso,
                    Codigo = "E-1",
                    IngresadoEn = ahora
                },
                new Ejemplar
                {
                    Id = prestado,
                    RecursoId = recurso,
                    Codigo = "E-2",
                    IngresadoEn = ahora
                },
                new Ejemplar
                {
                    Id = retirado,
                    RecursoId = recurso,
                    Codigo = "E-3",
                    IngresadoEn = ahora,
                    Retirado = true
                });
            db.Prestamos.Add(new Prestamo
            {
                SocioId = socio,
                EjemplarId = prestado,
                Estado = EstadoPrestamo.Activo,
                SolicitadoEn = ahora,
                EntregadoEn = ahora,
                FechaLimite = ahora.AddDays(7)
            });
            await db.SaveChangesAsync();
        }

        var servicio = new ServicioDeCatalogo(new FabricaBib(opciones));

        // Actuar
        var ejemplares = await servicio.ListarEjemplaresAsync(recurso);

        // Verificar
        Assert.Equal(3, ejemplares.Count);
        Assert.True(Assert.Single(ejemplares, e => e.Id == libre).Disponible);
        Assert.False(Assert.Single(ejemplares, e => e.Id == prestado).Disponible);
        Assert.False(Assert.Single(ejemplares, e => e.Id == retirado).Disponible);

        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.ListarEjemplaresAsync(Guid.NewGuid()));
        Assert.Equal(TipoError.NoEncontrado, excepcion.Tipo);
        Assert.Equal("catalogo.recursoNoExiste", excepcion.Codigo);
    }

    [Fact]
    public async Task Prestamos_lista_los_propios_y_los_administrativos_con_su_filtro()
    {
        // Preparar: dos socios, dos recursos y tres préstamos en estados distintos.
        var opciones = Opciones("prestamos-lecturas");
        var ahora = new DateTimeOffset(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);
        var socio1 = Guid.NewGuid();
        var socio2 = Guid.NewGuid();
        var recurso1 = Guid.NewGuid();
        var recurso2 = Guid.NewGuid();
        var ejemplar1 = Guid.NewGuid();
        var ejemplar2 = Guid.NewGuid();
        var ejemplar3 = Guid.NewGuid();
        var idActivo = Guid.NewGuid();
        var idDevuelto = Guid.NewGuid();
        var idSolicitado = Guid.NewGuid();

        await using (var db = new BibliotecaDbContext(opciones))
        {
            db.Socios.AddRange(
                new Socio
                {
                    Id = socio1,
                    UsuarioId = socio1,
                    NumeroSocio = "SOC-1",
                    AltaEn = ahora
                },
                new Socio
                {
                    Id = socio2,
                    UsuarioId = socio2,
                    NumeroSocio = "SOC-2",
                    AltaEn = ahora
                });

            db.Recursos.AddRange(
                new Recurso
                {
                    Id = recurso1,
                    Titulo = "Clean Architecture",
                    Autor = "Robert C. Martin",
                    Activo = true,
                    CostoReposicionUsd = 35m
                },
                new Recurso
                {
                    Id = recurso2,
                    Titulo = "Refactoring",
                    Autor = "Martin Fowler",
                    Activo = true,
                    CostoReposicionUsd = 40m
                });

            db.Ejemplares.AddRange(
                new Ejemplar
                {
                    Id = ejemplar1,
                    RecursoId = recurso1,
                    Codigo = "EJ-1",
                    IngresadoEn = ahora
                },
                new Ejemplar
                {
                    Id = ejemplar2,
                    RecursoId = recurso1,
                    Codigo = "EJ-2",
                    IngresadoEn = ahora
                },
                new Ejemplar
                {
                    Id = ejemplar3,
                    RecursoId = recurso2,
                    Codigo = "EJ-3",
                    IngresadoEn = ahora
                });

            db.Prestamos.AddRange(
                new Prestamo
                {
                    Id = idActivo,
                    SocioId = socio1,
                    EjemplarId = ejemplar1,
                    Estado = EstadoPrestamo.Activo,
                    SolicitadoEn = ahora.AddDays(-2),
                    EntregadoEn = ahora.AddDays(-2),
                    FechaLimite = ahora.AddDays(5)
                },
                new Prestamo
                {
                    Id = idDevuelto,
                    SocioId = socio1,
                    EjemplarId = ejemplar2,
                    Estado = EstadoPrestamo.Devuelto,
                    SolicitadoEn = ahora.AddDays(-10),
                    EntregadoEn = ahora.AddDays(-10),
                    ResueltoEn = ahora.AddDays(-2),
                    FechaLimite = ahora.AddDays(-3)
                },
                new Prestamo
                {
                    Id = idSolicitado,
                    SocioId = socio2,
                    EjemplarId = ejemplar3,
                    Estado = EstadoPrestamo.Solicitado,
                    SolicitadoEn = ahora.AddDays(-1)
                });

            await db.SaveChangesAsync();
        }

        var servicio = new ServicioDePrestamos(
            new FabricaBib(opciones),
            new PermisosNulo(),
            new TasaFija(60m));

        // Actuar
        var mios = await servicio.ListarMiosAsync(socio1);
        var miosActivos = await servicio.ListarMiosAsync(socio1, EstadoPrestamo.Activo);
        var todos = await servicio.ListarAsync();
        var devueltos = await servicio.ListarAsync(EstadoPrestamo.Devuelto);

        // Verificar: orden descendente por solicitud y datos resueltos para la pantalla.
        Assert.Equal(new[] { idActivo, idDevuelto }, mios.Select(p => p.Id).ToArray());
        Assert.Equal(2, mios.Count);
        Assert.Equal(idActivo, mios[0].Id);
        Assert.Equal("SOC-1", mios[0].NumeroSocio);
        Assert.Equal("EJ-1", mios[0].EjemplarCodigo);
        Assert.Equal("Clean Architecture", mios[0].RecursoTitulo);
        Assert.Equal(recurso1, mios[0].RecursoId);
        Assert.Single(miosActivos);
        Assert.Equal(idActivo, miosActivos[0].Id);
        Assert.Equal(3, todos.Count);
        Assert.Single(devueltos);
        Assert.Equal(idDevuelto, devueltos[0].Id);
    }

    private static DbContextOptions<BibliotecaDbContext> Opciones(string nombre) =>
        new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseInMemoryDatabase($"{nombre}-{Guid.NewGuid():N}")
            .Options;

    private sealed class FabricaBib(DbContextOptions<BibliotecaDbContext> opciones)
        : IDbContextFactory<BibliotecaDbContext>
    {
        public BibliotecaDbContext CreateDbContext() => new(opciones);

        public Task<BibliotecaDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(CreateDbContext());
    }

    private sealed class PermisosNulo : IServicioDePermisos
    {
        public Task<HashSet<string>> OperacionesDeAsync(
            Guid usuarioId,
            CancellationToken cancelacion = default) =>
            Task.FromResult(new HashSet<string>(StringComparer.Ordinal));

        public Task OtorgarAsync(
            Guid usuarioId,
            string operacion,
            Guid solicitudId,
            DateTimeOffset momento,
            CancellationToken cancelacion = default) =>
            Task.CompletedTask;
    }

    private sealed class TasaFija(decimal valor) : IProveedorDeTasaDeCambio
    {
        public Task<TasaDeCambio?> ObtenerAsync(
            string monedaBase,
            string monedaDestino,
            CancellationToken cancelacion = default) =>
            Task.FromResult<TasaDeCambio?>(new TasaDeCambio(valor, DateTimeOffset.UtcNow));
    }
}
