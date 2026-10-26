using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Persistencia;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Permisos.Tests;

public class CoberturaDefectosCTests
{
    private static PermisosDbContext CrearDb(string nombre)
    {
        var opciones = new DbContextOptionsBuilder<PermisosDbContext>()
            .UseInMemoryDatabase(nombre)
            .Options;
        var db = new PermisosDbContext(opciones);
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public void RF_GP_02_ListarPendientes_solo_devuelve_estado_Pendiente()
    {
        // preparar
        using var db = CrearDb("c1");
        var admin = Guid.NewGuid();
        var solicitante = Guid.NewGuid();
        db.SolicitudesPermiso.AddRange(
            new SolicitudPermiso { Id = Guid.NewGuid(), SolicitanteId = solicitante, Operacion = "usuarios.listar", Estado = EstadoSolicitud.Pendiente, CreadaEn = DateTimeOffset.UtcNow.AddMinutes(-10) },
            new SolicitudPermiso { Id = Guid.NewGuid(), SolicitanteId = solicitante, Operacion = "usuarios.listar", Estado = EstadoSolicitud.Aprobada, CreadaEn = DateTimeOffset.UtcNow.AddMinutes(-5), AprobadaPorId = admin, AprobadaEn = DateTimeOffset.UtcNow },
            new SolicitudPermiso { Id = Guid.NewGuid(), SolicitanteId = solicitante, Operacion = "usuarios.listar", Estado = EstadoSolicitud.Aplicada, CreadaEn = DateTimeOffset.UtcNow.AddMinutes(-3), AprobadaPorId = admin, AprobadaEn = DateTimeOffset.UtcNow, AplicadaEn = DateTimeOffset.UtcNow }
        );
        db.SaveChanges();
        var fabrica = new FabricaInMemory(db);
        var svc = new ServicioDeSolicitudes(fabrica, new ServicioDePermisosFalso(), TimeProvider.System);

        // actuar
        var pendientes = svc.ListarPendientesAsync().GetAwaiter().GetResult();

        // verificar
        Assert.Single(pendientes);
        Assert.All(pendientes, p => Assert.Equal(EstadoSolicitud.Pendiente, p.Estado));
    }

    [Fact]
    public void RF_GP_03_Al_aprobar_se_pasa_a_Aplicada_y_se_aplica_permiso()
    {
        // preparar
        using var db = CrearDb("c3");
        var solicitante = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var id = Guid.NewGuid();
        db.SolicitudesPermiso.Add(new SolicitudPermiso { Id = id, SolicitanteId = solicitante, Operacion = "usuarios.listar", Estado = EstadoSolicitud.Pendiente, CreadaEn = DateTimeOffset.UtcNow });
        db.SaveChanges();
        var fabrica = new FabricaInMemory(db);
        var permisosFalso = new ServicioDePermisosFalso();
        var svc = new ServicioDeSolicitudes(fabrica, permisosFalso, TimeProvider.System);

        // actuar
        var res = svc.AprobarAsync(id, admin).GetAwaiter().GetResult();

        // verificar
        Assert.Equal(EstadoSolicitud.Aplicada, res.Estado);
        Assert.True(permisosFalso.Otorgado);
        Assert.NotNull(res.AplicadaEn);
    }

    [Fact]
    public void RF_GP_06_Aplicada_no_puede_volver_a_Aprobada_desde_tabla()
    {
        // preparar
        var admin = Guid.NewGuid();
        var solicitante = Guid.NewGuid();
        var s = new SolicitudPermiso { SolicitanteId = solicitante, Operacion = "x", Estado = EstadoSolicitud.Aplicada, CreadaEn = DateTimeOffset.UtcNow };

        // actuar
        var ex = Assert.Throws<ExcepcionDominio>(() => s.Aprobar(admin, DateTimeOffset.UtcNow));

        // verificar
        Assert.Equal(TipoError.ReglaDeNegocio, ex.Tipo);
        Assert.Equal(EstadoSolicitud.Aplicada, s.Estado);
    }

    [Fact]
    public void RF_GP_06_Rechazada_no_puede_llegar_a_Aplicada()
    {
        // preparar
        var s = new SolicitudPermiso { SolicitanteId = Guid.NewGuid(), Operacion = "x", Estado = EstadoSolicitud.Rechazada, CreadaEn = DateTimeOffset.UtcNow };

        // actuar
        var ex = Assert.Throws<ExcepcionDominio>(() => s.Aplicar(DateTimeOffset.UtcNow));

        // verificar
        Assert.Equal(TipoError.ReglaDeNegocio, ex.Tipo);
        Assert.Equal(EstadoSolicitud.Rechazada, s.Estado);
    }

    [Fact]
    public void RF_GP_06_Aprobada_no_puede_rechazarse_desde_tabla()
    {
        // preparar
        var solicitante = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var s = new SolicitudPermiso { SolicitanteId = solicitante, Operacion = "x", Estado = EstadoSolicitud.Aprobada, CreadaEn = DateTimeOffset.UtcNow };

        // actuar
        var ex = Assert.Throws<ExcepcionDominio>(() => s.Rechazar(admin, "motivo", DateTimeOffset.UtcNow));

        // verificar
        Assert.Equal(TipoError.ReglaDeNegocio, ex.Tipo);
        Assert.Equal(EstadoSolicitud.Aprobada, s.Estado);
    }

    [Fact]
    public void RF_GP_04_Rechazar_guarda_motivo()
    {
        // preparar
        var solicitante = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var s = new SolicitudPermiso { SolicitanteId = solicitante, Operacion = "x", Estado = EstadoSolicitud.Pendiente, CreadaEn = DateTimeOffset.UtcNow };

        // actuar
        s.Rechazar(admin, "razon", DateTimeOffset.UtcNow);

        // verificar
        Assert.False(string.IsNullOrWhiteSpace(s.MotivoRechazo));
        Assert.Equal("razon", s.MotivoRechazo);
    }

    [Fact]
    public void RF_GP_01_Estado_inicial_Pendiente()
    {
        Assert.Equal(EstadoSolicitud.Pendiente, EstadosSolicitud.Inicial);
    }

    [Fact]
    public void RF_GP_07_Auto_resolucion_bloqueada_al_rechazar()
    {
        var admin = Guid.NewGuid();
        var s = new SolicitudPermiso { SolicitanteId = admin, Operacion = "x", Estado = EstadoSolicitud.Pendiente, CreadaEn = DateTimeOffset.UtcNow };
        var ex = Assert.Throws<ExcepcionDominio>(() => s.Rechazar(admin, "x", DateTimeOffset.UtcNow));
        Assert.Equal(TipoError.ReglaDeNegocio, ex.Tipo);
    }

    private class ServicioDePermisosFalso : IServicioDePermisos
    {
        public bool Otorgado { get; private set; }
        public Task<HashSet<string>> OperacionesDeAsync(Guid usuarioId, CancellationToken cancelacion = default) => Task.FromResult(new HashSet<string>());
        public Task OtorgarAsync(Guid usuarioId, string operacion, Guid solicitudId, DateTimeOffset momento, CancellationToken cancelacion = default) { Otorgado = true; return Task.CompletedTask; }
    }

    private class FabricaInMemory(PermisosDbContext db) : IDbContextFactory<PermisosDbContext>
    {
        public PermisosDbContext CreateDbContext() => db;
        public Task<PermisosDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) => Task.FromResult(db);
    }
}
