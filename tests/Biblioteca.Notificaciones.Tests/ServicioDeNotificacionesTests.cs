using Biblioteca.Correo;
using Biblioteca.Correo.Persistencia;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Entidades;
using Biblioteca.Identidad.Persistencia;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Nucleo.Notificacion;
using Biblioteca.Notificaciones;
using Biblioteca.Notificaciones.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Notificaciones.Tests;

/// <summary>
/// Pruebas de la pieza 4 sin base ni red (RD-12): bandeja InMemory, usuarios
/// InMemory y un encolador falso. Cubre RF-NOT-01, 02, 04, 05, 06 y 07.
/// </summary>
public sealed class ServicioDeNotificacionesTests
{
    private readonly DbContextOptions<NotificacionesDbContext> _opcionesNotificaciones =
        new DbContextOptionsBuilder<NotificacionesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

    private readonly DbContextOptions<IdentidadDbContext> _opcionesIdentidad =
        new DbContextOptionsBuilder<IdentidadDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

    private readonly Guid _demoId = Guid.NewGuid();
    private readonly EncoladorFalso _encolador = new();
    private readonly ServicioDeNotificaciones _servicio;

    public ServicioDeNotificacionesTests()
    {
        using (var db = new IdentidadDbContext(_opcionesIdentidad))
        {
            db.Usuarios.Add(new Usuario
            {
                Id = _demoId,
                Nombre = "Socio demo",
                Correo = "demo@biblioteca.local",
                PasswordHash = "hash-de-prueba",
                Rol = Rol.Estandar,
                Activo = true
            });
            db.SaveChanges();
        }

        _servicio = new ServicioDeNotificaciones(
            new Fabrica<NotificacionesDbContext>(_opcionesNotificaciones),
            new Fabrica<IdentidadDbContext>(_opcionesIdentidad),
            _encolador,
            TimeProvider.System);
    }

    [Fact]
    public void Publicar_guarda_la_bandeja_y_encola_un_correo()
    {
        var referencia = Guid.NewGuid();

        _servicio.PublicarAsync(new DatosDeNotificacion(
            _demoId,
            "solicitud.aprobada",
            "Solicitud aprobada",
            "Tu solicitud fue aprobada.",
            referencia)).GetAwaiter().GetResult();

        using (var db = new NotificacionesDbContext(_opcionesNotificaciones))
        {
            var guardada = db.Notificaciones.AsNoTracking().Single();
            Assert.Equal(_demoId, guardada.UsuarioId);
            Assert.Equal("solicitud.aprobada", guardada.Tipo);
            Assert.Equal(referencia, guardada.ReferenciaId);
            Assert.False(guardada.Leida);
        }

        var llamada = Assert.Single(_encolador.Llamadas);
        Assert.Equal("demo@biblioteca.local", llamada.Destinatario);
        Assert.Equal("Solicitud aprobada", llamada.Asunto);
    }

    [Fact]
    public void Con_correo_desactivado_la_bandeja_queda_y_no_se_encola_nada()
    {
        _servicio.DesactivarCorreoAsync(_demoId).GetAwaiter().GetResult();
        _servicio.PublicarAsync(new DatosDeNotificacion(
            _demoId,
            "prestamo.aprobado",
            "Préstamo aprobado",
            "Tu préstamo fue aprobado.")).GetAwaiter().GetResult();

        using (var db = new NotificacionesDbContext(_opcionesNotificaciones))
        {
            Assert.Single(db.Notificaciones.AsNoTracking().ToList());
            Assert.False(db.Preferencias.AsNoTracking().Single().CorreoActivo);
        }

        Assert.Empty(_encolador.Llamadas);

        _servicio.ActivarCorreoAsync(_demoId).GetAwaiter().GetResult();
        _servicio.PublicarAsync(new DatosDeNotificacion(
            _demoId,
            "prestamo.aprobado",
            "Préstamo aprobado",
            "Otro préstamo aprobado.")).GetAwaiter().GetResult();

        Assert.Single(_encolador.Llamadas);
    }

    [Fact]
    public void Listar_mias_no_devuelve_las_de_otro_usuario()
    {
        var otro = Guid.NewGuid();
        _servicio.PublicarAsync(new DatosDeNotificacion(_demoId, "a", "A", "Cuerpo A")).GetAwaiter().GetResult();
        _servicio.PublicarAsync(new DatosDeNotificacion(otro, "b", "B", "Cuerpo B")).GetAwaiter().GetResult();

        var mias = _servicio.ListarMiasAsync(_demoId).GetAwaiter().GetResult();

        var propia = Assert.Single(mias);
        Assert.Equal("a", propia.Tipo);
    }

    [Fact]
    public void Marcar_leida_de_otro_usuario_se_rechaza_y_no_cambia_la_fila()
    {
        _servicio.PublicarAsync(new DatosDeNotificacion(_demoId, "a", "A", "Cuerpo")).GetAwaiter().GetResult();
        Guid id;
        using (var db = new NotificacionesDbContext(_opcionesNotificaciones))
        {
            id = db.Notificaciones.Single().Id;
        }

        var ex = Assert.Throws<ExcepcionDominio>(() =>
            _servicio.MarcarLeidaAsync(Guid.NewGuid(), id).GetAwaiter().GetResult());
        Assert.Equal("notificacion.noEncontrada", ex.Codigo);

        using (var db = new NotificacionesDbContext(_opcionesNotificaciones))
        {
            Assert.False(db.Notificaciones.AsNoTracking().Single().Leida);
        }

        _servicio.MarcarLeidaAsync(_demoId, id).GetAwaiter().GetResult();
        using (var db = new NotificacionesDbContext(_opcionesNotificaciones))
        {
            Assert.True(db.Notificaciones.AsNoTracking().Single().Leida);
        }
    }

    [Fact]
    public void Publicar_administradores_solo_alcanza_a_los_activos()
    {
        var activo = Guid.NewGuid();
        var inactivo = Guid.NewGuid();
        using (var db = new IdentidadDbContext(_opcionesIdentidad))
        {
            db.Usuarios.AddRange(
                new Usuario
                {
                    Id = activo,
                    Nombre = "Admin activo",
                    Correo = "admin@biblioteca.local",
                    PasswordHash = "hash-de-prueba",
                    Rol = Rol.Administrador,
                    Activo = true
                },
                new Usuario
                {
                    Id = inactivo,
                    Nombre = "Admin inactivo",
                    Correo = "inactivo@biblioteca.local",
                    PasswordHash = "hash-de-prueba",
                    Rol = Rol.Administrador,
                    Activo = false
                });
            db.SaveChanges();
        }

        _servicio.PublicarAdministradoresAsync(
            "solicitud.creada",
            "Nueva solicitud",
            "Cuerpo",
            Guid.NewGuid()).GetAwaiter().GetResult();

        using (var db = new NotificacionesDbContext(_opcionesNotificaciones))
        {
            var notificaciones = db.Notificaciones.AsNoTracking().ToList();
            Assert.Single(notificaciones);
            Assert.Equal(activo, notificaciones[0].UsuarioId);
        }
    }

    [Fact]
    public void Publicar_con_destinatario_invalido_deja_la_notificacion_y_no_falla()
    {
        // H-01: el canal de correo es best-effort; un destino mal formado no puede
        // tumbar la operación que originó el evento ni borrar la bandeja interna.
        var servicio = new ServicioDeNotificaciones(
            new Fabrica<NotificacionesDbContext>(_opcionesNotificaciones),
            new Fabrica<IdentidadDbContext>(_opcionesIdentidad),
            new EncoladorQueRechazaDestinatario(),
            TimeProvider.System);

        var fallo = Record.Exception(() => servicio.PublicarAsync(new DatosDeNotificacion(
            _demoId,
            "solicitud.aprobada",
            "Solicitud aprobada",
            "Tu solicitud fue aprobada.",
            Guid.NewGuid())).GetAwaiter().GetResult());

        Assert.Null(fallo);
        using var db = new NotificacionesDbContext(_opcionesNotificaciones);
        Assert.Single(db.Notificaciones.AsNoTracking().ToList());
    }

    [Fact]
    public void Encolar_con_destinatario_invalido_usa_codigo_estable()
    {
        // H-01: RD-07 exige ErrorDominio con código estable, no ArgumentException.
        var opciones = new DbContextOptionsBuilder<CorreoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        var encolador = new EncolaCorreo(new Fabrica<CorreoDbContext>(opciones), TimeProvider.System);

        var ex = Assert.Throws<ExcepcionDominio>(() => encolador.EncolarAsync(
            "correo-invalido", "Asunto", "Cuerpo").GetAwaiter().GetResult());

        Assert.Equal("correo.destinatarioInvalido", ex.Codigo);
    }

    [Fact]
    public void Publicar_dos_veces_el_mismo_evento_no_duplica()
    {
        // H-03: la publicación es idempotente por (destinatario, tipo, referencia);
        // un reintento del publicador no debe llenar dos veces la bandeja ni el correo.
        var encolador = new EncoladorQueCuenta();
        var servicio = new ServicioDeNotificaciones(
            new Fabrica<NotificacionesDbContext>(_opcionesNotificaciones),
            new Fabrica<IdentidadDbContext>(_opcionesIdentidad),
            encolador,
            TimeProvider.System);
        var datos = new DatosDeNotificacion(
            _demoId,
            "prestamo.aprobado",
            "Préstamo aprobado",
            "Tu préstamo fue aprobado.",
            Guid.NewGuid());

        servicio.PublicarAsync(datos).GetAwaiter().GetResult();
        servicio.PublicarAsync(datos).GetAwaiter().GetResult();

        using var db = new NotificacionesDbContext(_opcionesNotificaciones);
        Assert.Single(db.Notificaciones.AsNoTracking().ToList());
        Assert.Equal(1, encolador.Llamadas);
    }

    private sealed class EncoladorQueCuenta : IEncolaCorreo
    {
        public int Llamadas { get; private set; }

        public Task EncolarAsync(
            string destinatario,
            string asunto,
            string cuerpo,
            string? plantilla = null,
            string? datoPlantilla = null,
            CancellationToken cancelacion = default)
        {
            Llamadas++;
            return Task.CompletedTask;
        }
    }

    private sealed class EncoladorQueRechazaDestinatario : IEncolaCorreo
    {
        public Task EncolarAsync(
            string destinatario,
            string asunto,
            string cuerpo,
            string? plantilla = null,
            string? datoPlantilla = null,
            CancellationToken cancelacion = default)
            => throw ExcepcionDominio.Validacion(
                "correo.destinatarioInvalido",
                "El destinatario del correo no es válido.");
    }

    private sealed class Fabrica<T>(DbContextOptions<T> opciones) : IDbContextFactory<T>
        where T : DbContext
    {
        public T CreateDbContext() => (T)Activator.CreateInstance(typeof(T), opciones)!;

        public Task<T> CreateDbContextAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(CreateDbContext());
    }

    private sealed class EncoladorFalso : IEncolaCorreo
    {
        public List<(string Destinatario, string Asunto, string Cuerpo)> Llamadas { get; } = [];

        public Task EncolarAsync(
            string destinatario,
            string asunto,
            string cuerpo,
            string? plantilla = null,
            string? datoPlantilla = null,
            CancellationToken cancelacion = default)
        {
            Llamadas.Add((destinatario, asunto, cuerpo));
            return Task.CompletedTask;
        }
    }
}
