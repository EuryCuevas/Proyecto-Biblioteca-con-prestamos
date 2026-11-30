using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Persistencia;
using Biblioteca.Permisos.Solicitudes;
using Biblioteca.Reportes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Reportes.Tests;

/// <summary>
/// Reportes sin base ni red (RD-12): los contextos son InMemory y el servicio
/// recibe los mismos datos que vería la API. Cubre RF-REP-01..05, incluido el
/// ámbito de visibilidad del Estándar y la diferencia entre dos períodos.
/// </summary>
public sealed class ServicioDeReportesTests
{
    private readonly Guid _demoId = Guid.NewGuid();
    private readonly Guid _adminId = Guid.NewGuid();
    private readonly DateOnly _hoy = DateOnly.FromDateTime(DateTime.UtcNow);

    private readonly DbContextOptions<PermisosDbContext> _opcionesPermisos =
        new DbContextOptionsBuilder<PermisosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

    private readonly DbContextOptions<BibliotecaDbContext> _opcionesBiblioteca =
        new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

    private readonly ServicioDeReportes _servicio;

    public ServicioDeReportesTests()
    {
        SembrarPermisos();
        SembrarBiblioteca();

        _servicio = new ServicioDeReportes(
            new Fabrica<PermisosDbContext>(_opcionesPermisos),
            new Fabrica<BibliotecaDbContext>(_opcionesBiblioteca));
    }

    [Fact]
    public void Administrador_ve_las_cuatro_filas_y_solo_estado_y_total()
    {
        var filas = _servicio.SolicitudesPorEstadoAsync(
            _hoy.AddDays(-60), _hoy, _adminId, true).GetAwaiter().GetResult();

        Assert.Equal(4, filas.Count);
        Assert.All(filas, fila => Assert.Equal(1, fila.Total));
        Assert.Equal(2, typeof(FilaSolicitudesPorEstado).GetProperties().Length);
    }

    [Fact]
    public void Estandar_no_ve_la_solicitud_del_administrador()
    {
        var filas = _servicio.SolicitudesPorEstadoAsync(
            _hoy.AddDays(-60), _hoy, _demoId, false).GetAwaiter().GetResult();

        Assert.Equal(3, filas.Count);
        Assert.DoesNotContain(EstadoSolicitud.Pendiente, filas.Select(f => f.Estado));
    }

    [Fact]
    public void Puntualidad_agrupa_por_editorial_y_calcula_el_porcentaje()
    {
        var filas = _servicio.PuntualidadPorEditorialAsync(
            _hoy.AddDays(-60), _hoy, _adminId, true).GetAwaiter().GetResult();

        Assert.Equal(3, filas.Count); // 4 préstamos resueltos, 3 editoriales.

        var norte = filas.Single(f => f.Editorial == "Editorial Norte");
        Assert.Equal(2, norte.Total);
        Assert.Equal(1, norte.ATiempo);
        Assert.Equal(50m, norte.PorcentajeATiempo);

        Assert.Equal(100m, filas.Single(f => f.Editorial == "Prentice Hall").PorcentajeATiempo);
        Assert.Equal(100m, filas.Single(f => f.Editorial == "Editorial Sur").PorcentajeATiempo);
    }

    [Fact]
    public void Estandar_no_ve_el_prestamo_del_administrador()
    {
        var filas = _servicio.PuntualidadPorEditorialAsync(
            _hoy.AddDays(-60), _hoy, _demoId, false).GetAwaiter().GetResult();

        Assert.Equal(2, filas.Count);
        Assert.DoesNotContain("Editorial Sur", filas.Select(f => f.Editorial));
    }

    [Fact]
    public void Dos_rangos_distintos_devuelven_resultados_distintos()
    {
        var desdeAmplio = _hoy.AddDays(-60);
        var desdeSemana = _hoy.AddDays(-7);

        var solicitudesAmplias = _servicio.SolicitudesPorEstadoAsync(desdeAmplio, _hoy, _adminId, true).GetAwaiter().GetResult();
        var solicitudesSemana = _servicio.SolicitudesPorEstadoAsync(desdeSemana, _hoy, _adminId, true).GetAwaiter().GetResult();
        Assert.NotEqual(solicitudesAmplias.Count, solicitudesSemana.Count);

        var puntualidadAmplia = _servicio.PuntualidadPorEditorialAsync(desdeAmplio, _hoy, _adminId, true).GetAwaiter().GetResult();
        var puntualidadSemana = _servicio.PuntualidadPorEditorialAsync(desdeSemana, _hoy, _adminId, true).GetAwaiter().GetResult();
        Assert.NotEqual(puntualidadAmplia.Count, puntualidadSemana.Count);
        Assert.Contains(puntualidadAmplia, f => f.Editorial == "Prentice Hall");
        Assert.DoesNotContain(puntualidadSemana, f => f.Editorial == "Prentice Hall");
    }

    [Fact]
    public void Un_rango_invertido_se_rechaza_con_codigo_estable()
    {
        var ex = Assert.Throws<ExcepcionDominio>(() =>
            _servicio.SolicitudesPorEstadoAsync(_hoy, _hoy.AddDays(-1), _adminId, true)
                .GetAwaiter().GetResult());

        Assert.Equal("reporte.rangoInvalido", ex.Codigo);
    }

    [Fact]
    public void Prestamo_perdido_no_cuenta_como_devolucion()
    {
        // H-02: ResueltoEn también se llena al declarar un préstamo perdido, pero
        // ese préstamo no es una devolución y no debe entrar en el reporte.
        var opcionesPermisos = new DbContextOptionsBuilder<PermisosDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        var opcionesBiblioteca = new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var recurso = new Recurso
        {
            Id = Guid.NewGuid(),
            Titulo = "Perdido",
            Autor = "A",
            Editorial = "Editorial Perdida",
            Activo = true
        };
        var ejemplar = new Ejemplar
        {
            Id = Guid.NewGuid(),
            RecursoId = recurso.Id,
            Codigo = "P-1",
            IngresadoEn = DateTimeOffset.UtcNow.AddDays(-10)
        };
        var socio = new Socio
        {
            Id = _demoId,
            UsuarioId = _demoId,
            NumeroSocio = "DEM-0002",
            AltaEn = DateTimeOffset.UtcNow.AddDays(-10)
        };
        var resuelto = DateTimeOffset.UtcNow.AddDays(-1).ToOffset(TimeSpan.FromHours(-5));

        using (var db = new BibliotecaDbContext(opcionesBiblioteca))
        {
            db.Recursos.Add(recurso);
            db.Ejemplares.Add(ejemplar);
            db.Socios.Add(socio);
            db.Prestamos.Add(new Prestamo
            {
                Id = Guid.NewGuid(),
                SocioId = socio.Id,
                Socio = socio,
                EjemplarId = ejemplar.Id,
                Ejemplar = ejemplar,
                Estado = EstadoPrestamo.Perdido,
                SolicitadoEn = resuelto.AddDays(-3),
                EntregadoEn = resuelto.AddDays(-2),
                ResueltoEn = resuelto,
                FechaLimite = resuelto.AddDays(-1)
            });
            db.SaveChanges();
        }

        var servicio = new ServicioDeReportes(
            new Fabrica<PermisosDbContext>(opcionesPermisos),
            new Fabrica<BibliotecaDbContext>(opcionesBiblioteca));

        var filas = servicio.PuntualidadPorEditorialAsync(
            _hoy.AddDays(-7), _hoy, _adminId, true).GetAwaiter().GetResult();

        Assert.Empty(filas);
    }

    private void SembrarPermisos()
    {
        var ahora = DateTimeOffset.UtcNow;
        using var db = new PermisosDbContext(_opcionesPermisos);
        db.SolicitudesPermiso.AddRange(
            Solicitud(_demoId, EstadoSolicitud.Aprobada, ahora.AddDays(-40)),
            Solicitud(_demoId, EstadoSolicitud.Rechazada, ahora.AddDays(-40)),
            Solicitud(_demoId, EstadoSolicitud.Aplicada, ahora.AddDays(-5)),
            Solicitud(_adminId, EstadoSolicitud.Pendiente, ahora.AddDays(-5)));
        db.SaveChanges();
    }

    private void SembrarBiblioteca()
    {
        var ahora = DateTimeOffset.UtcNow;
        using var db = new BibliotecaDbContext(_opcionesBiblioteca);

        var prentice = new Recurso { Id = Guid.NewGuid(), Titulo = "A", Autor = "A", Editorial = "Prentice Hall", Activo = true };
        var norte = new Recurso { Id = Guid.NewGuid(), Titulo = "B", Autor = "B", Editorial = "Editorial Norte", Activo = true };
        var sur = new Recurso { Id = Guid.NewGuid(), Titulo = "C", Autor = "C", Editorial = "Editorial Sur", Activo = true };
        db.Recursos.AddRange(prentice, norte, sur);

        var e1 = new Ejemplar { Id = Guid.NewGuid(), RecursoId = prentice.Id, Codigo = "T-1", IngresadoEn = ahora };
        var e2 = new Ejemplar { Id = Guid.NewGuid(), RecursoId = norte.Id, Codigo = "N-1", IngresadoEn = ahora };
        var e3 = new Ejemplar { Id = Guid.NewGuid(), RecursoId = norte.Id, Codigo = "N-2", IngresadoEn = ahora };
        var e4 = new Ejemplar { Id = Guid.NewGuid(), RecursoId = sur.Id, Codigo = "S-1", IngresadoEn = ahora };
        db.Ejemplares.AddRange(e1, e2, e3, e4);

        var demo = new Socio { Id = _demoId, UsuarioId = _demoId, NumeroSocio = "DEM-0001", AltaEn = ahora };
        var admin = new Socio { Id = _adminId, UsuarioId = _adminId, NumeroSocio = "ADM-0001", AltaEn = ahora };
        db.Socios.AddRange(demo, admin);

        db.Prestamos.AddRange(
            Prestamo(demo, e1, ahora.AddDays(-40), ahora.AddDays(-38)),   // a tiempo
            Prestamo(demo, e2, ahora.AddDays(-5), ahora.AddDays(-6)),     // tarde
            Prestamo(demo, e3, ahora.AddDays(-5), ahora.AddDays(-2)),     // a tiempo
            Prestamo(admin, e4, ahora.AddDays(-5), ahora.AddDays(-4)));   // a tiempo
        db.SaveChanges();
    }

    private static SolicitudPermiso Solicitud(Guid solicitanteId, EstadoSolicitud estado, DateTimeOffset creadaEn)
        => new()
        {
            SolicitanteId = solicitanteId,
            Operacion = "reportes.prueba",
            Estado = estado,
            CreadaEn = creadaEn
        };

    private static Prestamo Prestamo(Socio socio, Ejemplar ejemplar, DateTimeOffset resueltoEn, DateTimeOffset fechaLimite)
        => new()
        {
            SocioId = socio.Id,
            Socio = socio,
            EjemplarId = ejemplar.Id,
            Ejemplar = ejemplar,
            Estado = EstadoPrestamo.Devuelto,
            SolicitadoEn = resueltoEn.AddDays(-3),
            EntregadoEn = resueltoEn.AddDays(-2),
            ResueltoEn = resueltoEn,
            FechaLimite = fechaLimite
        };

    private sealed class Fabrica<T>(DbContextOptions<T> opciones) : IDbContextFactory<T>
        where T : DbContext
    {
        public T CreateDbContext() => (T)Activator.CreateInstance(typeof(T), opciones)!;

        public Task<T> CreateDbContextAsync(CancellationToken cancelacion = default)
            => Task.FromResult(CreateDbContext());
    }
}
