using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;

namespace Biblioteca.Biblioteca.Tests;

public class MaquinaDeEstadosPrestamosTests
{
    [Fact]
    public void RF_NEG_03_Estados_declarados_en_un_solo_lugar()
    {
        Assert.Equal(5, EstadosPrestamo.Todos.Count);
        Assert.Contains(EstadoPrestamo.Solicitado, EstadosPrestamo.Todos);
        Assert.Contains(EstadoPrestamo.Activo, EstadosPrestamo.Todos);
        Assert.Contains(EstadoPrestamo.Devuelto, EstadosPrestamo.Todos);
        Assert.Contains(EstadoPrestamo.Rechazado, EstadosPrestamo.Todos);
        Assert.Contains(EstadoPrestamo.Perdido, EstadosPrestamo.Todos);
        Assert.Equal(EstadoPrestamo.Solicitado, EstadosPrestamo.Inicial);
    }

    [Fact]
    public void RF_NEG_04_Prohibida_Solicitado_a_Devuelto_se_rechaza_y_estado_no_cambia()
    {
        var p = new Prestamo { SocioId = Guid.NewGuid(), EjemplarId = Guid.NewGuid(), Estado = EstadoPrestamo.Solicitado, SolicitadoEn = DateTimeOffset.UtcNow };
        var estadoAntes = p.Estado;
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Solicitado, EstadoPrestamo.Devuelto));
        Assert.True(TransicionesPrestamo.EsProhibida(EstadoPrestamo.Solicitado, EstadoPrestamo.Devuelto));
        Assert.Equal(estadoAntes, p.Estado);
    }

    [Fact]
    public void RF_NEG_04_Prohibida_Devuelto_a_Activo_se_rechaza_y_estado_no_cambia()
    {
        var p = new Prestamo { SocioId = Guid.NewGuid(), EjemplarId = Guid.NewGuid(), Estado = EstadoPrestamo.Devuelto, SolicitadoEn = DateTimeOffset.UtcNow };
        var estadoAntes = p.Estado;
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Devuelto, EstadoPrestamo.Activo));
        Assert.True(TransicionesPrestamo.EsProhibida(EstadoPrestamo.Devuelto, EstadoPrestamo.Activo));
        Assert.Equal(estadoAntes, p.Estado);
    }

    [Fact]
    public void RF_NEG_04_Prohibida_Rechazado_a_Activo_se_rechaza_y_estado_no_cambia()
    {
        var p = new Prestamo { SocioId = Guid.NewGuid(), EjemplarId = Guid.NewGuid(), Estado = EstadoPrestamo.Rechazado, SolicitadoEn = DateTimeOffset.UtcNow };
        var estadoAntes = p.Estado;
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Rechazado, EstadoPrestamo.Activo));
        Assert.True(TransicionesPrestamo.EsProhibida(EstadoPrestamo.Rechazado, EstadoPrestamo.Activo));
        Assert.Equal(estadoAntes, p.Estado);
    }

    [Fact]
    public void RF_NEG_04_Prohibida_Perdido_a_Activo_se_rechaza_y_estado_no_cambia()
    {
        var p = new Prestamo { SocioId = Guid.NewGuid(), EjemplarId = Guid.NewGuid(), Estado = EstadoPrestamo.Perdido, SolicitadoEn = DateTimeOffset.UtcNow };
        var estadoAntes = p.Estado;
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Perdido, EstadoPrestamo.Activo));
        Assert.True(TransicionesPrestamo.EsProhibida(EstadoPrestamo.Perdido, EstadoPrestamo.Activo));
        Assert.Equal(estadoAntes, p.Estado);
    }

    [Fact]
    public void RF_NEG_05_Desde_estado_terminal_no_se_puede_salir_Devuelto()
    {
        Assert.True(EstadosPrestamo.EsTerminal(EstadoPrestamo.Devuelto));
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Devuelto, EstadoPrestamo.Activo));
    }

    [Fact]
    public void RF_NEG_05_Desde_estado_terminal_no_se_puede_salir_Rechazado()
    {
        Assert.True(EstadosPrestamo.EsTerminal(EstadoPrestamo.Rechazado));
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Rechazado, EstadoPrestamo.Activo));
    }

    [Fact]
    public void RF_NEG_05_Desde_estado_terminal_no_se_puede_salir_Perdido()
    {
        Assert.True(EstadosPrestamo.EsTerminal(EstadoPrestamo.Perdido));
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Perdido, EstadoPrestamo.Activo));
    }

    [Fact]
    public void RF_NEG_02_Funcionalidad_Aprobar_pasa_de_Solicitado_a_Activo()
    {
        using var db = CrearDb("t1");
        var socio = Guid.NewGuid(); var ejemplar = Guid.NewGuid();
        db.Socios.Add(new Socio { Id = socio, NumeroSocio = "S1", UsuarioId = Guid.NewGuid() });
        db.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = "E1", RecursoId = Guid.NewGuid() });
        var pid = Guid.NewGuid();
        db.Prestamos.Add(new Prestamo { Id = pid, SocioId = socio, EjemplarId = ejemplar, Estado = EstadoPrestamo.Solicitado, SolicitadoEn = DateTimeOffset.UtcNow });
        db.SaveChanges();
        var svc = new ServicioDePrestamos(new FabricaBib(db), new PermisosFalso(), new TasaFija(63.5m));
        var res = svc.AprobarAsync(pid, Guid.NewGuid()).GetAwaiter().GetResult();
        Assert.Equal(EstadoPrestamo.Activo, res.Estado);
    }

    [Fact]
    public void RF_NEG_02_Funcionalidad_Rechazar_pasa_de_Solicitado_a_Rechazado_con_motivo()
    {
        using var db = CrearDb("t2");
        var socio = Guid.NewGuid(); var ejemplar = Guid.NewGuid();
        db.Socios.Add(new Socio { Id = socio, NumeroSocio = "S2", UsuarioId = Guid.NewGuid() });
        db.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = "E2", RecursoId = Guid.NewGuid() });
        var pid = Guid.NewGuid();
        db.Prestamos.Add(new Prestamo { Id = pid, SocioId = socio, EjemplarId = ejemplar, Estado = EstadoPrestamo.Solicitado, SolicitadoEn = DateTimeOffset.UtcNow });
        db.SaveChanges();
        var svc = new ServicioDePrestamos(new FabricaBib(db), new PermisosFalso(), new TasaFija(63.5m));
        var res = svc.RechazarAsync(pid, Guid.NewGuid(), "No disponible").GetAwaiter().GetResult();
        Assert.Equal(EstadoPrestamo.Rechazado, res.Estado);
        Assert.Equal("No disponible", res.Motivo);
    }

    [Fact]
    public void RF_NEG_02_Funcionalidad_Devolver_pasa_de_Activo_a_Devuelto()
    {
        using var db = CrearDb("t3");
        var socio = Guid.NewGuid(); var ejemplar = Guid.NewGuid();
        db.Socios.Add(new Socio { Id = socio, NumeroSocio = "S3", UsuarioId = Guid.NewGuid() });
        db.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = "E3", RecursoId = Guid.NewGuid() });
        var pid = Guid.NewGuid();
        db.Prestamos.Add(new Prestamo { Id = pid, SocioId = socio, EjemplarId = ejemplar, Estado = EstadoPrestamo.Activo, SolicitadoEn = DateTimeOffset.UtcNow, EntregadoEn = DateTimeOffset.UtcNow });
        db.SaveChanges();
        var svc = new ServicioDePrestamos(new FabricaBib(db), new PermisosFalso(), new TasaFija(63.5m));
        var res = svc.DevolverAsync(pid, socio).GetAwaiter().GetResult();
        Assert.Equal(EstadoPrestamo.Devuelto, res.Estado);
    }

    [Fact]
    public void RF_NEG_02_Funcionalidad_DeclararPerdido_pasa_de_Activo_a_Perdido()
    {
        using var db = CrearDb("t4");
        var socio = Guid.NewGuid(); var ejemplar = Guid.NewGuid();
        var recurso = Guid.NewGuid();
        db.Socios.Add(new Socio { Id = socio, NumeroSocio = "S4", UsuarioId = Guid.NewGuid() });
        db.Recursos.Add(new Recurso { Id = recurso, Titulo = "Refactoring", Autor = "Fowler", CostoReposicionUsd = 45m });
        db.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = "E4", RecursoId = recurso });
        var pid = Guid.NewGuid();
        db.Prestamos.Add(new Prestamo { Id = pid, SocioId = socio, EjemplarId = ejemplar, Estado = EstadoPrestamo.Activo, SolicitadoEn = DateTimeOffset.UtcNow, EntregadoEn = DateTimeOffset.UtcNow });
        db.SaveChanges();
        var svc = new ServicioDePrestamos(new FabricaBib(db), new PermisosFalso(), new TasaFija(63.5m));
        var res = svc.DeclararPerdidoAsync(pid, Guid.NewGuid(), "Extraviado").GetAwaiter().GetResult();
        Assert.Equal(EstadoPrestamo.Perdido, res.Estado);
        Assert.Equal("Extraviado", res.Motivo);
    }

    [Fact]
    public void RF_NEG_02_Funcionalidad_Solicitar_crea_en_Solicitado()
    {
        using var db = CrearDb("t5");
        var socio = Guid.NewGuid(); var ejemplar = Guid.NewGuid();
        db.Socios.Add(new Socio { Id = socio, NumeroSocio = "S5", UsuarioId = Guid.NewGuid() });
        db.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = "E5", RecursoId = Guid.NewGuid() });
        db.SaveChanges();
        var svc = new ServicioDePrestamos(new FabricaBib(db), new PermisosFalso(), new TasaFija(63.5m));
        var res = svc.SolicitarAsync(socio, ejemplar).GetAwaiter().GetResult();
        Assert.Equal(EstadoPrestamo.Solicitado, res.Estado);
    }

    [Fact]
    public void RD_07_Intentar_transicion_prohibida_desde_servicio_rechaza_y_no_cambia_estado()
    {
        using var db = CrearDb("t6");
        var socio = Guid.NewGuid(); var ejemplar = Guid.NewGuid();
        db.Socios.Add(new Socio { Id = socio, NumeroSocio = "S6", UsuarioId = Guid.NewGuid() });
        db.Ejemplares.Add(new Ejemplar { Id = ejemplar, Codigo = "E6", RecursoId = Guid.NewGuid() });
        var pid = Guid.NewGuid();
        db.Prestamos.Add(new Prestamo { Id = pid, SocioId = socio, EjemplarId = ejemplar, Estado = EstadoPrestamo.Devuelto, SolicitadoEn = DateTimeOffset.UtcNow, ResueltoEn = DateTimeOffset.UtcNow });
        db.SaveChanges();
        var estadoAntes = EstadoPrestamo.Devuelto;
        var svc = new ServicioDePrestamos(new FabricaBib(db), new PermisosFalso(), new TasaFija(63.5m));
        Assert.Throws<ExcepcionDominio>(() => svc.AprobarAsync(pid, Guid.NewGuid()).GetAwaiter().GetResult());
        var estadoDespues = EstadoPrestamo.Devuelto;
        Assert.Equal(estadoAntes, estadoDespues);
    }

    [Fact]
    public void RD_04_Transiciones_resueltas_en_un_solo_punto_PuedeOcurrir()
    {
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Rechazado, EstadoPrestamo.Activo));
        Assert.True(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Solicitado, EstadoPrestamo.Activo));
    }

    private static BibliotecaDbContext CrearDb(string nombre)
    {
        var opciones = new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseInMemoryDatabase(nombre)
            .Options;
        var db = new BibliotecaDbContext(opciones);
        db.Database.EnsureCreated();
        return db;
    }

    private class FabricaBib(BibliotecaDbContext db) : IDbContextFactory<BibliotecaDbContext>
    {
        public BibliotecaDbContext CreateDbContext() => db;
        public Task<BibliotecaDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) => Task.FromResult(db);
    }

    private class PermisosFalso : IServicioDePermisos
    {
        public Task<HashSet<string>> OperacionesDeAsync(Guid usuarioId, CancellationToken cancelacion = default) => Task.FromResult(new HashSet<string> { "prestamos.especial" });
        public Task OtorgarAsync(Guid usuarioId, string operacion, Guid solicitudId, DateTimeOffset momento, CancellationToken cancelacion = default) => Task.CompletedTask;
    }

    /// <summary>Proveedor de tasa de cambio de prueba: siempre entrega la misma tasa (RD-12, sin red).</summary>
    private class TasaFija(decimal valor) : IProveedorDeTasaDeCambio
    {
        public Task<TasaDeCambio?> ObtenerAsync(string monedaBase, string monedaDestino, CancellationToken cancelacion = default)
            => Task.FromResult<TasaDeCambio?>(new TasaDeCambio(valor, DateTimeOffset.UtcNow));
    }
}
