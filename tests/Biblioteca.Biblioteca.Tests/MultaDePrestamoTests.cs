using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using global::Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Biblioteca.Tests;

/// <summary>
/// La multa del préstamo perdido: la operación del negocio que usa datos de la
/// API externa de tasas de cambio.
///
/// El proveedor de la tasa se sustituye por un doble determinista —la operación
/// se prueba sin red (RD-12)— porque lo que se comprueba aquí es el cálculo y
/// su tratamiento del fallo, no la disponibilidad del proveedor real. El
/// contexto es InMemory y la fábrica entrega instancias nuevas contra el mismo
/// almacén, porque el servicio dispone el contexto de cada operación.
/// </summary>
public class MultaDePrestamoTests
{
    private readonly DbContextOptions<BibliotecaDbContext> _opciones =
        new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

    private readonly IProveedorDeTasaDeCambio _tasaFija = new TasaFija(63.5m);

    [Fact]
    public void DeclararPerdido_calcula_y_congela_la_multa_con_la_tasa_del_dia()
    {
        var (prestamoId, socioId) = SembrarPrestamoActivo("M1", costoReposicionUsd: 45m);

        var svc = new ServicioDePrestamos(new FabricaBib(_opciones), new PermisosNulo(), _tasaFija);
        var res = svc.DeclararPerdidoAsync(prestamoId, Guid.NewGuid(), "Extraviado").GetAwaiter().GetResult();

        // La multa es el costo de reposición convertido con la tasa del día.
        Assert.Equal(EstadoPrestamo.Perdido, res.Estado);
        Assert.Equal(45m, res.MultaUsd);
        Assert.Equal(63.5m, res.TasaUsada);
        Assert.Equal(2857.50m, res.MultaDop);
        Assert.NotNull(res.MultaCalculadaEn);

        // Y queda congelada en el préstamo: las consultas posteriores no la recalculan.
        using var db = new BibliotecaDbContext(_opciones);
        var fila = db.Prestamos.AsNoTracking().Single(p => p.Id == prestamoId);
        Assert.Equal(2857.50m, fila.MultaDop);
        Assert.Equal(socioId, fila.SocioId);
    }

    [Fact]
    public void DeclararPerdido_redondea_la_multa_a_dos_decimales()
    {
        var (prestamoId, _) = SembrarPrestamoActivo("M2", costoReposicionUsd: 10.25m);

        var svc = new ServicioDePrestamos(new FabricaBib(_opciones), new PermisosNulo(), new TasaFija(61.333m));
        var res = svc.DeclararPerdidoAsync(prestamoId, Guid.NewGuid(), "Extraviado").GetAwaiter().GetResult();

        Assert.Equal(628.66m, res.MultaDop); // 10.25 * 61.333 = 628.66325 -> 628.66
    }

    [Fact]
    public void DeclararPerdido_sin_tasa_disponible_rechaza_en_control_y_no_cambia_el_estado()
    {
        var (prestamoId, _) = SembrarPrestamoActivo("M3", costoReposicionUsd: 45m);

        // El proveedor no está disponible: clave sin definir o API caída.
        var svc = new ServicioDePrestamos(new FabricaBib(_opciones), new PermisosNulo(), new TasaNoDisponible());
        var ex = Assert.Throws<ExcepcionDominio>(
            () => svc.DeclararPerdidoAsync(prestamoId, Guid.NewGuid(), "Extraviado").GetAwaiter().GetResult());

        // Rechazo controlado con mensaje comprensible (RD-07, RD-08), no una
        // excepción sin manejar.
        Assert.Equal(TipoError.ReglaDeNegocio, ex.Tipo);
        Assert.Equal("prestamo.tasaNoDisponible", ex.Codigo);

        // Y el préstamo quedó exactamente como estaba: Activo, sin multa.
        using var db = new BibliotecaDbContext(_opciones);
        var fila = db.Prestamos.AsNoTracking().Single(p => p.Id == prestamoId);
        Assert.Equal(EstadoPrestamo.Activo, fila.Estado);
        Assert.Null(fila.MultaDop);
        Assert.Null(fila.MultaUsd);
        Assert.Null(fila.TasaUsada);
        Assert.Null(fila.ResueltoEn);
    }

    [Fact]
    public void DeclararPerdido_sin_costo_de_reposicion_rechaza_en_control_y_no_cambia_el_estado()
    {
        var (prestamoId, _) = SembrarPrestamoActivo("M4", costoReposicionUsd: null);

        var svc = new ServicioDePrestamos(new FabricaBib(_opciones), new PermisosNulo(), _tasaFija);
        var ex = Assert.Throws<ExcepcionDominio>(
            () => svc.DeclararPerdidoAsync(prestamoId, Guid.NewGuid(), "Extraviado").GetAwaiter().GetResult());

        Assert.Equal(TipoError.ReglaDeNegocio, ex.Tipo);
        Assert.Equal("prestamo.costoDeReposicionAusente", ex.Codigo);

        using var db = new BibliotecaDbContext(_opciones);
        var fila = db.Prestamos.AsNoTracking().Single(p => p.Id == prestamoId);
        Assert.Equal(EstadoPrestamo.Activo, fila.Estado);
    }

    // =====================================================================================
    // Auxiliares.
    // =====================================================================================

    private (Guid PrestamoId, Guid SocioId) SembrarPrestamoActivo(string codigo, decimal? costoReposicionUsd)
    {
        var socio = Guid.NewGuid();
        var recurso = Guid.NewGuid();
        var ejemplar = Guid.NewGuid();
        var prestamo = Guid.NewGuid();

        using var db = new BibliotecaDbContext(_opciones);
        db.Database.EnsureCreated();
        db.Socios.Add(new Socio { Id = socio, NumeroSocio = codigo + "-S", UsuarioId = Guid.NewGuid() });
        db.Recursos.Add(new Recurso
        {
            Id = recurso,
            Titulo = "Clean Code",
            Autor = "Martin",
            CostoReposicionUsd = costoReposicionUsd
        });
        db.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = codigo, RecursoId = recurso });
        db.Prestamos.Add(new Prestamo
        {
            Id = prestamo,
            SocioId = socio,
            EjemplarId = ejemplar,
            Estado = EstadoPrestamo.Activo,
            SolicitadoEn = DateTimeOffset.UtcNow,
            EntregadoEn = DateTimeOffset.UtcNow
        });
        db.SaveChanges();
        return (prestamo, socio);
    }

    private sealed class FabricaBib(DbContextOptions<BibliotecaDbContext> opciones) : IDbContextFactory<BibliotecaDbContext>
    {
        public BibliotecaDbContext CreateDbContext() => new(opciones);

        public Task<BibliotecaDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(new BibliotecaDbContext(opciones));
    }

    private sealed class PermisosNulo : IServicioDePermisos
    {
        public Task<HashSet<string>> OperacionesDeAsync(Guid usuarioId, CancellationToken cancelacion = default) =>
            Task.FromResult(new HashSet<string>());

        public Task OtorgarAsync(Guid usuarioId, string operacion, Guid solicitudId, DateTimeOffset momento, CancellationToken cancelacion = default) =>
            Task.CompletedTask;
    }

    private sealed class TasaFija(decimal valor) : IProveedorDeTasaDeCambio
    {
        public Task<TasaDeCambio?> ObtenerAsync(string monedaBase, string monedaDestino, CancellationToken cancelacion = default) =>
            Task.FromResult<TasaDeCambio?>(new TasaDeCambio(valor, DateTimeOffset.UtcNow));
    }

    private sealed class TasaNoDisponible : IProveedorDeTasaDeCambio
    {
        public Task<TasaDeCambio?> ObtenerAsync(string monedaBase, string monedaDestino, CancellationToken cancelacion = default) =>
            Task.FromResult<TasaDeCambio?>(null);
    }
}
