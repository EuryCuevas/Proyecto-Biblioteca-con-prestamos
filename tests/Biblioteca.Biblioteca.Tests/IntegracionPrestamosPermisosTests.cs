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
    public void Integracion_SolicitarEspecial_rechazado_sin_permiso_y_permitido_tras_aprobar_solicitud()
    {
        // preparar
        using var dbBib = CrearBib("ib1");
        var opcionesPer = new DbContextOptionsBuilder<PermisosDbContext>().UseInMemoryDatabase("ip1").Options;
        using var dbPer = new PermisosDbContext(opcionesPer);
        dbPer.Database.EnsureCreated();
        var socio = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var ejemplar = Guid.NewGuid();
        dbBib.Socios.Add(new Socio { Id = socio, NumeroSocio = "SI1", UsuarioId = socio });
        dbBib.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = "EI1", RecursoId = Guid.NewGuid() });
        dbBib.SaveChanges();

        var fabricaBib = new FabricaBib(dbBib);
        var fabricaPer = new FabricaPerm(opcionesPer);
        var permisos = new ServicioDePermisos(fabricaPer);
        var prestamos = new ServicioDePrestamos(fabricaBib, permisos, new TasaFija(63.5m));

        // actuar 1 - sin permiso aprobado
        var ex1 = Assert.Throws<ExcepcionDominio>(() => prestamos.SolicitarEspecialAsync(socio, ejemplar).GetAwaiter().GetResult());
        Assert.Equal(TipoError.ReglaDeNegocio, ex1.Tipo);

        // actuar 2 - crear, aprobar y aplicar solicitud de permiso prestamos.especial
        var solId = Guid.NewGuid();
        dbPer.SolicitudesPermiso.Add(new SolicitudPermiso { Id = solId, SolicitanteId = socio, Operacion = "prestamos.especial", Estado = EstadoSolicitud.Pendiente, CreadaEn = DateTimeOffset.UtcNow });
        dbPer.SaveChanges();
        var sol = dbPer.SolicitudesPermiso.First(s => s.Id == solId);
        sol.Aprobar(admin, DateTimeOffset.UtcNow);
        sol.Aplicar(DateTimeOffset.UtcNow);
        dbPer.Permisos.Add(new Permiso { UsuarioId = sol.SolicitanteId, Operacion = sol.Operacion, OtorgadoEn = DateTimeOffset.UtcNow, SolicitudId = sol.Id });
        dbPer.SaveChanges();

        // actuar 3 - ahora debe permitir
        var res = prestamos.SolicitarEspecialAsync(socio, ejemplar).GetAwaiter().GetResult();

        // verificar
        Assert.Equal(EstadoPrestamo.Solicitado, res.Estado);
    }

    private static BibliotecaDbContext CrearBib(string nombre)
    {
        var opciones = new DbContextOptionsBuilder<BibliotecaDbContext>().UseInMemoryDatabase(nombre).Options;
        var db = new BibliotecaDbContext(opciones);
        db.Database.EnsureCreated();
        return db;
    }

    private static PermisosDbContext CrearPer(string nombre)
    {
        var opciones = new DbContextOptionsBuilder<PermisosDbContext>().UseInMemoryDatabase(nombre).Options;
        var db = new PermisosDbContext(opciones);
        db.Database.EnsureCreated();
        return db;
    }

    private class FabricaBib(BibliotecaDbContext db) : IDbContextFactory<BibliotecaDbContext>
    {
        public BibliotecaDbContext CreateDbContext() => db;
        public Task<BibliotecaDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) => Task.FromResult(db);
    }

    private class FabricaPerm(DbContextOptions<PermisosDbContext> opciones) : IDbContextFactory<PermisosDbContext>
    {
        public PermisosDbContext CreateDbContext() => new PermisosDbContext(opciones);
        public Task<PermisosDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) => Task.FromResult(new PermisosDbContext(opciones));
    }

    /// <summary>Proveedor de tasa de cambio de prueba: siempre entrega la misma tasa (RD-12, sin red).</summary>
    private class TasaFija(decimal valor) : IProveedorDeTasaDeCambio
    {
        public Task<TasaDeCambio?> ObtenerAsync(string monedaBase, string monedaDestino, CancellationToken cancelacion = default)
            => Task.FromResult<TasaDeCambio?>(new TasaDeCambio(valor, DateTimeOffset.UtcNow));
    }
}
