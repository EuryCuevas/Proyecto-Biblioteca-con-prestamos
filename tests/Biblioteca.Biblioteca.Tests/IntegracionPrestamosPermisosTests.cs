using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Persistencia;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Biblioteca.Tests;

public class IntegracionPrestamosPermisosTests
{
    [Fact]
    public async Task Integracion_SolicitarEspecial_rechazado_sin_permiso_y_permitido_tras_aprobar_solicitud()
    {
        // Preparar: negocio y Gestión de Permisos reales, en bases InMemory
        // separadas. El socio no tiene todavía el permiso prestamos.especial.
        var opcionesBib = OpcionesBiblioteca("integracion-especial");
        var opcionesPer = OpcionesPermisos("integracion-especial-permisos");
        var socio = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var ejemplar = Guid.NewGuid();
        var recurso = Guid.NewGuid();

        await using (var dbBib = new BibliotecaDbContext(opcionesBib))
        {
            await dbBib.Database.EnsureCreatedAsync();
            dbBib.Socios.Add(new Socio
            {
                Id = socio,
                UsuarioId = socio,
                NumeroSocio = "SI1",
                AltaEn = DateTimeOffset.UtcNow
            });
            dbBib.Recursos.Add(new Recurso
            {
                Id = recurso,
                Titulo = "Refactoring",
                Autor = "Martin Fowler",
                Activo = true,
                CostoReposicionUsd = 40m
            });
            dbBib.Ejemplares.Add(new Ejemplar
            {
                Id = ejemplar,
                RecursoId = recurso,
                Codigo = "EI1",
                IngresadoEn = DateTimeOffset.UtcNow
            });
            await dbBib.SaveChangesAsync();
        }

        var fabricaPer = new FabricaPerm(opcionesPer);
        var permisos = new ServicioDePermisos(fabricaPer);
        var solicitudes = new ServicioDeSolicitudes(fabricaPer, permisos, TimeProvider.System);
        var prestamos = new ServicioDePrestamos(
            new FabricaBibNueva(opcionesBib),
            permisos,
            new TasaFija(63.5m));

        // Actuar 1: sin permiso aprobado, la solicitud especial se rechaza.
        var rechazo = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => prestamos.SolicitarEspecialAsync(socio, ejemplar));

        // Verificar 1: rechazo controlado y ningún préstamo creado.
        Assert.Equal(TipoError.ReglaDeNegocio, rechazo.Tipo);
        Assert.Equal("prestamo.permisoRequerido", rechazo.Codigo);
        await using (var dbBib = new BibliotecaDbContext(opcionesBib))
        {
            Assert.False(await dbBib.Prestamos.AnyAsync(p => p.SocioId == socio));
        }

        // Actuar 2: crear y aprobar la solicitud con los servicios reales de
        // Gestión de Permisos; la aprobación aplica el permiso automáticamente.
        var solicitud = await solicitudes.CrearAsync(socio, "prestamos.especial");
        var resuelta = await solicitudes.AprobarAsync(solicitud.Id, admin);

        // Verificar 2: la solicitud queda aplicada y el permiso existe en vivo.
        Assert.Equal(EstadoSolicitud.Aplicada, resuelta.Estado);
        var operaciones = await permisos.OperacionesDeAsync(socio);
        Assert.Contains("prestamos.especial", operaciones);

        // Actuar 3: ahora la solicitud especial sí se permite.
        var prestamo = await prestamos.SolicitarEspecialAsync(socio, ejemplar);

        // Verificar 3: nace en Solicitado y queda persistido.
        Assert.Equal(EstadoPrestamo.Solicitado, prestamo.Estado);
        await using (var dbBib = new BibliotecaDbContext(opcionesBib))
        {
            var persistido = await dbBib.Prestamos
                .AsNoTracking()
                .SingleAsync(p => p.Id == prestamo.Id);
            Assert.Equal(EstadoPrestamo.Solicitado, persistido.Estado);
        }
    }

    [Fact]
    public async Task Integracion_Solicitar_rechaza_controlado_un_ejemplar_con_prestamo_vivo_y_lo_libera_al_resolver()
    {
        // Preparar: dos socios y un solo ejemplar. La fábrica crea un contexto
        // NUEVO por llamada —como hace el host— porque los métodos async del
        // servicio disponen el contexto que usan.
        var opcionesBib = OpcionesBiblioteca("integracion-disponibilidad");
        var opcionesPer = OpcionesPermisos("integracion-disponibilidad-permisos");
        var socio1 = Guid.NewGuid();
        var socio2 = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var ejemplar = Guid.NewGuid();
        var recurso = Guid.NewGuid();

        await using (var dbBib = new BibliotecaDbContext(opcionesBib))
        {
            await dbBib.Database.EnsureCreatedAsync();
            dbBib.Socios.Add(new Socio
            {
                Id = socio1,
                UsuarioId = socio1,
                NumeroSocio = "SI4",
                AltaEn = DateTimeOffset.UtcNow
            });
            dbBib.Socios.Add(new Socio
            {
                Id = socio2,
                UsuarioId = socio2,
                NumeroSocio = "SI5",
                AltaEn = DateTimeOffset.UtcNow
            });
            dbBib.Recursos.Add(new Recurso
            {
                Id = recurso,
                Titulo = "Clean Architecture",
                Autor = "Robert C. Martin",
                Activo = true,
                CostoReposicionUsd = 35m
            });
            dbBib.Ejemplares.Add(new Ejemplar
            {
                Id = ejemplar,
                RecursoId = recurso,
                Codigo = "EI3",
                IngresadoEn = DateTimeOffset.UtcNow
            });
            await dbBib.SaveChangesAsync();
        }

        var permisos = new ServicioDePermisos(new FabricaPerm(opcionesPer));
        var prestamos = new ServicioDePrestamos(
            new FabricaBibNueva(opcionesBib),
            permisos,
            new TasaFija(63.5m));

        // Actuar 1: el primer socio pide el ejemplar —el préstamo nace vivo.
        var primero = await prestamos.SolicitarAsync(socio1, ejemplar);

        // Verificar 1: queda Solicitado.
        Assert.Equal(EstadoPrestamo.Solicitado, primero.Estado);

        // Actuar 2: otro socio pide el MISMO ejemplar —rechazo controlado, no un
        // error de base (RD-07). Sin esta regla, el índice UX_Prestamo_EjemplarVivo
        // dejaría escapar un 500 sin manejar.
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => prestamos.SolicitarAsync(socio2, ejemplar));

        // Verificar 2: rechazo estable y el ejemplar sigue retenido por el primero.
        Assert.Equal(TipoError.ReglaDeNegocio, excepcion.Tipo);
        Assert.Equal("prestamo.ejemplarNoDisponible", excepcion.Codigo);
        await using (var dbBib = new BibliotecaDbContext(opcionesBib))
        {
            Assert.Equal(1, await dbBib.Prestamos.CountAsync(p => p.EjemplarId == ejemplar));
        }

        // Actuar 3: se aprueba y se devuelve —el préstamo queda terminal y el
        // ejemplar vuelve a poder pedirse.
        await prestamos.AprobarAsync(primero.Id, admin);
        await prestamos.DevolverAsync(primero.Id, socio1);
        var segundo = await prestamos.SolicitarAsync(socio2, ejemplar);

        // Verificar 3: el segundo préstamo nace Solicitado y el primero quedó Devuelto.
        Assert.Equal(EstadoPrestamo.Solicitado, segundo.Estado);
        await using (var dbBib = new BibliotecaDbContext(opcionesBib))
        {
            Assert.Equal(
                EstadoPrestamo.Devuelto,
                (await dbBib.Prestamos.AsNoTracking().SingleAsync(p => p.Id == primero.Id)).Estado);
        }
    }

    private static DbContextOptions<BibliotecaDbContext> OpcionesBiblioteca(string nombre) =>
        new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseInMemoryDatabase($"{nombre}-{Guid.NewGuid():N}")
            .Options;

    private static DbContextOptions<PermisosDbContext> OpcionesPermisos(string nombre) =>
        new DbContextOptionsBuilder<PermisosDbContext>()
            .UseInMemoryDatabase($"{nombre}-{Guid.NewGuid():N}")
            .Options;

    /// <summary>
    /// Fábrica que crea un contexto nuevo por llamada, como hace el host: los
    /// métodos async del servicio disponen el contexto que usan.
    /// </summary>
    private sealed class FabricaBibNueva(DbContextOptions<BibliotecaDbContext> opciones)
        : IDbContextFactory<BibliotecaDbContext>
    {
        public BibliotecaDbContext CreateDbContext() => new(opciones);

        public Task<BibliotecaDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(CreateDbContext());
    }

    private sealed class FabricaPerm(DbContextOptions<PermisosDbContext> opciones)
        : IDbContextFactory<PermisosDbContext>
    {
        public PermisosDbContext CreateDbContext() => new(opciones);

        public Task<PermisosDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(new PermisosDbContext(opciones));
    }

    /// <summary>Proveedor de tasa de cambio de prueba: siempre entrega la misma tasa (RD-12, sin red).</summary>
    private sealed class TasaFija(decimal valor) : IProveedorDeTasaDeCambio
    {
        public Task<TasaDeCambio?> ObtenerAsync(
            string monedaBase,
            string monedaDestino,
            CancellationToken cancelacion = default) =>
            Task.FromResult<TasaDeCambio?>(new TasaDeCambio(valor, DateTimeOffset.UtcNow));
    }
}
