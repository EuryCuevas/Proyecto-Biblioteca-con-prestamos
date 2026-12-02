using System.Text.Json.Serialization;
using Biblioteca.Auditoria;
using Biblioteca.Auditoria.Persistencia;
using Biblioteca.Api.Integraciones;
using Biblioteca.Api.ManiojoDeErrores;
using Biblioteca.Api.Seguridad;
using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Correo;
using Biblioteca.Correo.Persistencia;
using Biblioteca.Documentos;
using Biblioteca.Documentos.Persistencia;
using Biblioteca.Nucleo.Notificacion;
using Biblioteca.Notificaciones;
using Biblioteca.Notificaciones.Persistencia;
using Biblioteca.Reportes;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Acceso;
using Biblioteca.Identidad.Administracion;
using Biblioteca.Identidad.Autorizacion;
using Biblioteca.Identidad.Contrasenas;
using Biblioteca.Identidad.Entidades;
using Biblioteca.Identidad.Persistencia;
using Biblioteca.Identidad.Registro;
using Biblioteca.Identidad.Sesiones;
using Biblioteca.Nucleo.Auditoria;
using Biblioteca.Nucleo.Configuracion;
using Biblioteca.Permisos.Persistencia;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================================
// Configuración. Las credenciales llegan por variables de entorno; nunca están en
// appsettings.json ni en el repositorio (RD-10, RF-NOT-13).
// =============================================================================================
builder.Services
    .AddOptions<OpcionesCorreo>()
    .Bind(builder.Configuration.GetSection(OpcionesCorreo.Seccion))
    // La base pública de los enlaces del correo es un dato de despliegue, no un dato de
    // la petición. Se exige al arrancar para que una instalación sin configurar falle
    // donde se arregla —la configuración— y no más tarde, con un enlace roto ya enviado.
    .Validate(
        opciones => Uri.TryCreate(opciones.UrlBasePublica, UriKind.Absolute, out _),
        "Falta una base publica valida para los enlaces del correo. Defina la variable de " +
        "entorno Correo__UrlBasePublica, por ejemplo https://biblioteca.ejemplo.test (RD-10).")
    .Validate(
        opciones => opciones.MaximoIntentos > 0,
        "Correo:MaximoIntentos debe ser mayor que cero (RF-NOT-10).")
    .ValidateOnStart();

// =============================================================================================
// Persistencia: un contexto por pieza, con el proveedor SQL Server registrado sólo en el
// host. Cada componente es dueño de sus propias tablas (RD-01, RD-03).
// =============================================================================================
var conexion = builder.Configuration.GetConnectionString("Biblioteca")
    ?? throw new InvalidOperationException(
        "Falta la cadena de conexión 'Biblioteca'. Defina la variable de entorno " +
        "ConnectionStrings__Biblioteca (RD-10).");

// Las MIGRACIONES viven en el host (Biblioteca.Api), no en las piezas. Motivo: una
// migración generada referencia extensiones del proveedor SQL Server, y si viviera
// en la pieza obligaría a que el dominio dependiera del proveedor. Con las migraciones
// en el host, las tres piezas siguen siendo autónomas y sin proveedor (RD-01).
builder.Services.AddDbContextFactory<IdentidadDbContext>(o => o.UseSqlServer(conexion, sql =>
    sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

builder.Services.AddDbContextFactory<CorreoDbContext>(o => o.UseSqlServer(conexion, sql =>
    sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

builder.Services.AddDbContextFactory<BibliotecaDbContext>(o => o.UseSqlServer(conexion, sql =>
    sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

builder.Services.AddDbContextFactory<PermisosDbContext>(o => o.UseSqlServer(conexion, sql =>
    sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

// Pieza 3 del Core: Manejador de documentos (RF-DOC-*). El proveedor SQL Server
// sigue registrado sólo en el host; la pieza no lo conoce (RD-01).
builder.Services.AddDbContextFactory<DocumentosDbContext>(o => o.UseSqlServer(conexion, sql =>
    sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

// Pieza 4: notificaciones. Tablas propias, proveedor SQL Server sólo en el host (RD-01).
builder.Services.AddDbContextFactory<NotificacionesDbContext>(o => o.UseSqlServer(conexion, sql =>
    sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

// Pieza 6: historial de auditoría. Tabla propia e inmutable desde la aplicación (RF-AUD-06).
builder.Services.AddDbContextFactory<AuditoriaDbContext>(o => o.UseSqlServer(conexion, sql =>
    sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

// Un único reloj para todo el sistema (RD-11). Inyectarlo hace que los plazos de
// 15 minutos y las vigencias sean comprobables con un reloj simulado en las pruebas.
builder.Services.AddSingleton(TimeProvider.System);

// =============================================================================================
// Sesiones: la pieza es dueña de la lógica (crear, cerrar, revocar, resolver). El host
// sólo traduce HTTP en llamadas a este servicio (RD-02).
// =============================================================================================
builder.Services.AddScoped<IServicioDeSesiones, ServicioDeSesiones>();

// =============================================================================================
// Registro y activación (RF-CA-01, 02, 14, 15, 16, 17). La pieza decide; el host traduce.
// =============================================================================================
builder.Services.AddScoped<IServicioDeRegistro, ServicioDeRegistro>();

// =============================================================================================
// Acceso: decide si una pareja de credenciales abre sesión, y con qué restricciones
// (cuenta activa, bloqueo por intentos). Va aparte de las sesiones porque aquél da de
// baja el ciclo de vida de una credencial ya emitida, y esto no sabe nada de eso
// (RF-CA-03, RF-CA-07, RF-CA-18, RF-CA-19, RF-CA-15).
// =============================================================================================
builder.Services.AddScoped<IServicioDeAcceso, ServicioDeAcceso>();

// Contraseñas: recuperación, restablecimiento y cambio propio. Va aparte del acceso
// porque no se ocupa de abrir sesión, sino de lo que hace un usuario que ya no puede
// (RF-CA-09, RF-CA-10).
builder.Services.AddScoped<IServicioDeContrasenas, ServicioDeContrasenas>();

// Administración de usuarios: listado, cambio de rol y activación/desactivación. Va
// aparte de las otras cuatro piezas porque es la única que trata a un usuario sobre
// los demás en lugar de sobre sí mismo, y porque su exigencia de rol es distinta: las
// cuatro anteriores admiten Estándar y Administrador, y ésta sólo Administrador
// (RF-CA-04, RF-CA-06, RF-CA-08, RF-CA-20, RF-CA-21).
builder.Services.AddScoped<IServicioDeAdministracion, ServicioDeAdministracion>();

// Gestión de permisos (pieza 2, RF-GP-01..07)
builder.Services.AddScoped<IServicioDeSolicitudes, ServicioDeSolicitudes>();
builder.Services.AddScoped<IServicioDePermisos, ServicioDePermisos>();

// Préstamos / Negocio (pieza 3)
builder.Services.AddScoped<Biblioteca.Biblioteca.Prestamos.IServicioDePrestamos, Biblioteca.Biblioteca.Prestamos.ServicioDePrestamos>();

// Lecturas del catálogo y de la inscripción de socio. El socio se crea de forma
// perezosa al abrir sesión (SesionController) para que una cuenta nueva pueda
// operar el módulo de préstamos sin intervención manual en la base.
builder.Services.AddScoped<IServicioDeCatalogo, ServicioDeCatalogo>();
builder.Services.AddScoped<IServicioDeSocios, ServicioDeSocios>();

// API externa de tasas de cambio: la multa del préstamo perdido se calcula con
// la tasa USD→DOP del día. La clave llega por ApiTasaDeCambio__Clave desde el
// .env no versionado (RD-10) y nunca se registra en trazas (RD-08).
builder.Services.AddHttpClient("tasas", cliente => cliente.Timeout = TimeSpan.FromSeconds(8));
// El logger de HttpClient escribe la URL de la petición y la clave viaja en la
// ruta; se silencia para que la clave no acabe en las trazas del contenedor.
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
builder.Services.AddSingleton<Biblioteca.Biblioteca.Prestamos.IProveedorDeTasaDeCambio>(
    proveedor => new ClienteDeTasaDeCambio(
        proveedor.GetRequiredService<IHttpClientFactory>(),
        builder.Configuration["ApiTasaDeCambio:Clave"] ?? string.Empty,
        builder.Configuration["ApiTasaDeCambio:UrlBase"] ?? ClienteDeTasaDeCambio.UrlPorDefecto));

// Manejador de documentos (pieza 3 del Core, RF-DOC-*). La carpeta donde viven
// los archivos es un dato de despliegue y llega por variables de entorno
// Documentos__* (RD-10); en el contenedor apunta a un volumen con nombre para
// que los archivos sobrevivan a destruirlo (RF-DOC-05).
var opcionesDeDocumentos = new OpcionesDeDocumentos
{
    RutaDeArchivos = builder.Configuration["Documentos:RutaDeArchivos"] ?? "documentos",
    TamanoMaximoEnBytes = long.TryParse(
        builder.Configuration["Documentos:TamanoMaximoEnBytes"], out var tamano) && tamano > 0
        ? tamano
        : OpcionesDeDocumentos.TamanoMaximoPorDefecto
};
builder.Services.AddSingleton(opcionesDeDocumentos);
builder.Services.AddSingleton<IAlmacenDeArchivos, AlmacenDeArchivosEnDisco>();
builder.Services.AddScoped<IServicioDeDocumentos, ServicioDeDocumentos>();

// El hash de contraseña se inyecta, no se instancia dentro del servicio, para que las
// pruebas puedan sustituirlo por uno rápido. El algoritmo por defecto es PBKDF2 con sal
// propia del usuario: es el que garantiza RF-CA-02 sin que escribamos criptografía a mano.
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

// =============================================================================================
// Correo: se registra únicamente el puerto. La implementación escribe en la cola y NO
// abre conexión SMTP durante una operación de negocio (RF-NOT-08).
// =============================================================================================
builder.Services.AddScoped<IEncolaCorreo, EncolaCorreo>();
builder.Services.AddScoped<SmtpEntregador>();

// Lectura de la cola para el Administrador: sin SMTP ni acceso a la base —el caso
// del contenedor— es la vía para recuperar el enlace de activación y el código de
// recuperación (RF-NOT-08/09).
builder.Services.AddScoped<IConsultaDeCorreo, ConsultaDeCorreo>();

// =============================================================================================
// Notificaciones: una sola instancia por petición sirve a la bandeja (IServicio) y
// al puerto de publicación que usan Permisos y Préstamos (RF-NOT-01..07).
// =============================================================================================
builder.Services.AddScoped<ServicioDeNotificaciones>();
builder.Services.AddScoped<IServicioDeNotificaciones>(proveedor =>
    proveedor.GetRequiredService<ServicioDeNotificaciones>());
builder.Services.AddScoped<IPublicaNotificacion>(proveedor =>
    proveedor.GetRequiredService<ServicioDeNotificaciones>());

// =============================================================================================
// Reportes: agregan en SQL a partir de los contextos de Permisos y Biblioteca, sin
// tablas propias y sin exponer entidades (RF-REP-01..05).
// =============================================================================================
builder.Services.AddScoped<IServicioDeReportes, ServicioDeReportes>();

// =============================================================================================
// Auditoría: la Pieza 6 sustituye al sumidero de la Práctica 1 en el mismo puerto. Las
// piezas 1-3 siguen publicando sin conocer la persistencia (RF-AUD-01, RD-03).
// =============================================================================================
builder.Services.AddScoped<ServicioDeAuditoria>();
builder.Services.AddScoped<IPublicaAuditoria>(servicios
    => servicios.GetRequiredService<ServicioDeAuditoria>());
builder.Services.AddScoped<IServicioDeAuditoria>(servicios
    => servicios.GetRequiredService<ServicioDeAuditoria>());

// =============================================================================================
// Autorización: la exigencia de rol vive ÚNICAMENTE en PoliticaDeOperaciones (RF-CA-05).
// =============================================================================================
builder.Services.AddSingleton<IAuthorizationHandler, RequisitoDeOperacionHandler>();

builder.Services.AddAuthentication(EsquemaAutenticacion.Nombre)
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions,
               AutenticacionPorSesion>(EsquemaAutenticacion.Nombre, _ => { });

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .AddAuthenticationSchemes(EsquemaAutenticacion.Nombre)
        // Este requisito es lo que hace que RequisitoDeOperacionHandler se ejecute en
        // TODA acción que no sea [AllowAnonymous]. ASP.NET sólo invoca un handler si
        // alguna política le pide su requisito, y sin esta línea ninguna lo pedía: el
        // handler quedaba registrado y muerto, y la exigencia de rol de RF-CA-05 no
        // se comprobaba en ninguna petición. El guard de arranque declaraba la
        // operación y la política la conocía, pero nadie la evaluaba.
        .AddRequirements(new RequisitoDeOperacion())
        .Build());

builder.Services.AddControllers(opciones =>
{
    // Si alguna acción no declara [RequiereOperacion], la aplicación no arranca (RF-CA-05).
    opciones.Conventions.Add(new ValidarOperacionesDeclaradasConvention());
})
// Los enums van y vuelven como texto en TODA la API: sale "rol": "Estandar" y acepta
// {"rol": "Administrador"}.
//
// La línea que estaba aquí era ConfigureHttpJsonOptions(...), y no hacía nada. Esa
// llamada configura el serializador de las APIs mínimas y de HttpResponse.Json, no el de
// los controladores; como todas las respuestas de esta API salen de controladores, el
// efecto era cero. Peor: daba la impresión de que el problema estaba resuelto, porque
// el mismo repository tenía las dos cosas —
//   - SesionController proyectando el rol a texto a mano (.ToString()), de modo que
//     /sesion/iniciar y /sesion/yo sí parecían tratarlo bien, y
//   - el listado y el cambio de rol hablando con el enum crudo, que salía como 0 y
//     rechazaba "Administrador" con un 400.
// DosEndpoints que usan el mismo enum de dos maneras distintas.
.AddJsonOptions(opciones =>
    opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// Aplica las migraciones de las seis piezas al arrancar.
await Biblioteca.Api.ExtensionesDeMigracion.AplicarMigracionesAsync(app.Services);

// Siembra el primer Administrador, el socio de demostración y el catálogo mínimo,
// SÓLO si la base está vacía y las variables Siembra__* están definidas. Ver
// SiembraInicial: sin esto, revisar el proyecto en contenedor sería imposible.
await Biblioteca.Api.SiembraInicial.SembrarAsync(app.Services, app.Configuration);

// El frontend compilado vive en wwwroot. En desarrollo se sirve con Vite y su proxy;
// en la entrega, la misma API lo publica en el 8080 para no abrir otro puerto.
app.UseDefaultFiles();
app.UseStaticFiles();

// Traduce los rechazos controlados a respuestas HTTP limpias, sin filtrar internals (RD-08).
app.UseMiddleware<ManejadorDeExcepciones>();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Las rutas del cliente (React Router) no existen como archivos: se responde con
// index.html para que un refresco en /catalogo siga funcionando. Sólo se activa cuando
// el build está presente, para no alterar las pruebas de la API que no compilan el frontend.
var carpetaDelFrontend = app.Environment.WebRootPath
    ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var indexDelFrontend = Path.Combine(carpetaDelFrontend, "index.html");
if (File.Exists(indexDelFrontend))
{
    // El fallback es el armazón público del cliente: la autenticación la resuelve el
    // propio SPA y, sobre todo, la API en cada operación. Si heredara la política de
    // repliegue, un refresco en /catalogo respondería 401 antes de cargar la aplicación.
    app.MapFallbackToFile("index.html").AllowAnonymous();
}

app.Run();

/// <summary>Expuesto para las pruebas de integración con WebApplicationFactory.</summary>
public partial class Program;
