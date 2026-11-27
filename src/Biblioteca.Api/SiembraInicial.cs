using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Entidades;
using Biblioteca.Identidad.Password;
using Biblioteca.Identidad.Persistencia;
using Biblioteca.Permisos.Persistencia;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Api;

/// <summary>
/// Siembra el primer Administrador, un socio de demostración, el catálogo mínimo
/// para operar el negocio y el histórico de hace 40 y 5 días que hace verificables
/// los reportes —SÓLO cuando la base está vacía.
///
/// El motivo es la revisión en contenedor: la base no publica puertos y no hay
/// endpoints de catálogo ni de creación del primer Administrador, así que sin esta
/// siembra quien revisa no puede probar la administración, los permisos ni los
/// préstamos. Las credenciales llegan por variables de entorno
/// <c>Siembra__AdminCorreo</c>, <c>Siembra__AdminContrasena</c>,
/// <c>Siembra__DemoCorreo</c> y <c>Siembra__DemoContrasena</c> (RD-10): nunca se
/// escriben en el código. Sin ellas la siembra se omite y queda un aviso en el log.
/// </summary>
/// <remarks>
/// En cuanto la base tiene un usuario —o el catálogo un recurso— la siembra no toca
/// nada: arrancar dos veces no duplica filas, y una base con datos reales no se
/// modifica. Las contraseñas sembradas pasan por la misma política y el mismo hash
/// con sal que el registro (RF-CA-02, RF-CA-14).
/// </remarks>
public static class SiembraInicial
{
    /// <summary>Id fijo del recurso de demostración, documentado en el README.</summary>
    public static readonly Guid RecursoDemoId = new("11111111-1111-1111-1111-111111111111");

    /// <summary>Id fijo del ejemplar de demostración, documentado en el README.</summary>
    public static readonly Guid EjemplarDemoId = new("22222222-2222-2222-2222-222222222222");

    /// <summary>
    /// Segundo ejemplar del recurso demo: permite repetir el flujo de préstamos
    /// (solicitar → aprobar → declarar-perdido) sin reiniciar la base.
    /// </summary>
    public static readonly Guid EjemplarDemo2Id = new("33333333-3333-3333-3333-333333333333");

    /// <summary>Editorial distinta para que el reporte de puntualidad tenga más de un grupo.</summary>
    public static readonly Guid RecursoNorteId = new("44444444-4444-4444-4444-444444444444");

    /// <summary>Tercera editorial: el préstamo del Administrador la hace ver más datos.</summary>
    public static readonly Guid RecursoSurId = new("55555555-5555-5555-5555-555555555555");

    public static readonly Guid EjemplarNorte1Id = new("66666666-6666-6666-6666-666666666666");
    public static readonly Guid EjemplarNorte2Id = new("77777777-7777-7777-7777-777777777777");
    public static readonly Guid EjemplarSur1Id = new("88888888-8888-8888-8888-888888888888");

    public static async Task SembrarAsync(
        IServiceProvider servicios,
        IConfiguration configuracion,
        CancellationToken cancelacion = default)
    {
        using var alcance = servicios.CreateScope();
        var proveedor = alcance.ServiceProvider;

        var logger = proveedor.GetRequiredService<ILoggerFactory>()
            .CreateLogger("SiembraInicial");
        var hasher = proveedor.GetRequiredService<IPasswordHasher<Usuario>>();
        var fabricaIdentidad = proveedor.GetRequiredService<IDbContextFactory<IdentidadDbContext>>();
        var fabricaBiblioteca = proveedor.GetRequiredService<IDbContextFactory<BibliotecaDbContext>>();
        var fabricaPermisos = proveedor.GetRequiredService<IDbContextFactory<PermisosDbContext>>();

        var ahora = DateTimeOffset.UtcNow;

        // --- Usuarios: sólo si no hay ninguno --------------------------------
        var sembrados = new List<(Guid Id, string NumeroSocio)>();

        await using (var db = await fabricaIdentidad.CreateDbContextAsync(cancelacion))
        {
            if (await db.Usuarios.AnyAsync(cancelacion))
            {
                return; // La base ya tiene usuarios: no se siembra nada.
            }

            var admin = ConstruirUsuario(
                hasher,
                nombre: "Administrador de la Biblioteca",
                correo: configuracion["Siembra:AdminCorreo"],
                contrasena: configuracion["Siembra:AdminContrasena"],
                Rol.Administrador,
                ahora);

            if (admin is null)
            {
                logger.LogWarning(
                    "Siembra omitida: Siembra__AdminCorreo / Siembra__AdminContrasena no están definidas o la contraseña no cumple la política.");
            }
            else
            {
                db.Usuarios.Add(admin);
                sembrados.Add((admin.Id, "ADM-0001"));
                logger.LogInformation("Primer Administrador sembrado: {Correo}", admin.Correo);
            }

            var demo = ConstruirUsuario(
                hasher,
                nombre: "Socio de Demostración",
                correo: configuracion["Siembra:DemoCorreo"],
                contrasena: configuracion["Siembra:DemoContrasena"],
                Rol.Estandar,
                ahora);

            if (demo is not null)
            {
                db.Usuarios.Add(demo);
                sembrados.Add((demo.Id, "DEM-0001"));
                logger.LogInformation("Socio de demostración sembrado: {Correo}", demo.Correo);
            }

            if (sembrados.Count > 0)
            {
                await db.SaveChangesAsync(cancelacion);
            }
        }

        // --- Socios y catálogo: sólo si el módulo de negocio está vacío ------
        await using (var db = await fabricaBiblioteca.CreateDbContextAsync(cancelacion))
        {
            // Los usuarios sembrados también son socios: así quien revisa puede
            // pedir y devolver préstamos sin necesitar un endpoint de catálogo.
            if (sembrados.Count > 0 && !await db.Socios.AnyAsync(cancelacion))
            {
                foreach (var (id, numero) in sembrados)
                {
                    db.Socios.Add(new Socio
                    {
                        Id = id,
                        UsuarioId = id,
                        NumeroSocio = numero,
                        AltaEn = ahora,
                        Activo = true
                    });
                }
            }

            if (!await db.Recursos.AnyAsync(cancelacion))
            {
                db.Recursos.Add(new Recurso
                {
                    Id = RecursoDemoId,
                    Titulo = "Clean Code",
                    Autor = "Robert C. Martin",
                    Editorial = "Prentice Hall",
                    Activo = true,
                    // Alimenta la multa del préstamo perdido (API externa de tasas).
                    CostoReposicionUsd = 45m
                });

                db.Ejemplares.Add(new Ejemplar
                {
                    Id = EjemplarDemoId,
                    RecursoId = RecursoDemoId,
                    Codigo = "DEMO-1",
                    IngresadoEn = ahora,
                    Retirado = false
                });

                db.Ejemplares.Add(new Ejemplar
                {
                    Id = EjemplarDemo2Id,
                    RecursoId = RecursoDemoId,
                    Codigo = "DEMO-2",
                    IngresadoEn = ahora,
                    Retirado = false
                });

                // Dos editoriales adicionales: el reporte agrupa por Editorial y
                // necesita más de un grupo para demostrar la agregación (RF-REP-03).
                db.Recursos.AddRange(
                    new Recurso
                    {
                        Id = RecursoNorteId,
                        Titulo = "Historico de puntualidad Norte",
                        Autor = "Demostracion",
                        Editorial = "Editorial Norte",
                        Activo = true,
                        CostoReposicionUsd = 30m
                    },
                    new Recurso
                    {
                        Id = RecursoSurId,
                        Titulo = "Historico de puntualidad Sur",
                        Autor = "Demostracion",
                        Editorial = "Editorial Sur",
                        Activo = true,
                        CostoReposicionUsd = 25m
                    });

                db.Ejemplares.AddRange(
                    new Ejemplar
                    {
                        Id = EjemplarNorte1Id,
                        RecursoId = RecursoNorteId,
                        Codigo = "REP-N-1",
                        IngresadoEn = ahora,
                        Retirado = false
                    },
                    new Ejemplar
                    {
                        Id = EjemplarNorte2Id,
                        RecursoId = RecursoNorteId,
                        Codigo = "REP-N-2",
                        IngresadoEn = ahora,
                        Retirado = false
                    },
                    new Ejemplar
                    {
                        Id = EjemplarSur1Id,
                        RecursoId = RecursoSurId,
                        Codigo = "REP-S-1",
                        IngresadoEn = ahora,
                        Retirado = false
                    });

                logger.LogInformation("Catálogo de demostración sembrado (ejemplar {Ejemplar}).", EjemplarDemoId);
            }

            // Histórico resuelto: hace 40 días queda fuera de la última semana y
            // hace 5 días entra en ella. Así RF-REP-05 se comprueba sin tocar la
            // base entre dos consultas (RD-12).
            if (!await db.Prestamos.AnyAsync(cancelacion) && sembrados.Count > 0)
            {
                var demoId = sembrados.FirstOrDefault(s => s.NumeroSocio == "DEM-0001").Id;
                var adminId = sembrados.FirstOrDefault(s => s.NumeroSocio == "ADM-0001").Id;
                var hace40 = ahora.AddDays(-40);
                var hace5 = ahora.AddDays(-5);

                if (demoId != Guid.Empty)
                {
                    db.Prestamos.AddRange(
                        PrestamoHistorico(demoId, EjemplarDemoId, hace40, hace40.AddDays(2)),
                        PrestamoHistorico(demoId, EjemplarDemo2Id, hace5, hace5.AddDays(-1)),
                        PrestamoHistorico(demoId, EjemplarNorte1Id, hace5, hace5.AddDays(3)),
                        PrestamoHistorico(demoId, EjemplarNorte2Id, hace40, hace40.AddDays(-3)));
                }

                if (adminId != Guid.Empty)
                {
                    db.Prestamos.Add(PrestamoHistorico(adminId, EjemplarSur1Id, hace5, hace5.AddDays(1)));
                }

                logger.LogInformation("Histórico de préstamos sembrado para el reporte de puntualidad.");
            }

            await db.SaveChangesAsync(cancelacion);
        }

        // --- Solicitudes históricas: estados y dos fechas para el reporte ----
        await using (var db = await fabricaPermisos.CreateDbContextAsync(cancelacion))
        {
            if (!await db.SolicitudesPermiso.AnyAsync(cancelacion) && sembrados.Count > 0)
            {
                var demoId = sembrados.FirstOrDefault(s => s.NumeroSocio == "DEM-0001").Id;
                var adminId = sembrados.FirstOrDefault(s => s.NumeroSocio == "ADM-0001").Id;
                var hace40 = ahora.AddDays(-40);
                var hace5 = ahora.AddDays(-5);

                if (demoId != Guid.Empty)
                {
                    db.SolicitudesPermiso.AddRange(
                        new SolicitudPermiso
                        {
                            SolicitanteId = demoId,
                            Operacion = Operaciones.ReportesSolicitudesPorEstado,
                            Estado = EstadoSolicitud.Aprobada,
                            CreadaEn = hace40,
                            AprobadaEn = hace40.AddDays(1)
                        },
                        new SolicitudPermiso
                        {
                            SolicitanteId = demoId,
                            Operacion = Operaciones.ReportesSolicitudesPorEstado,
                            Estado = EstadoSolicitud.Rechazada,
                            CreadaEn = hace40,
                            RechazadaEn = hace40.AddDays(1),
                            MotivoRechazo = "Histórico de demostración"
                        },
                        new SolicitudPermiso
                        {
                            SolicitanteId = demoId,
                            Operacion = Operaciones.ReportesPuntualidadPorEditorial,
                            Estado = EstadoSolicitud.Aplicada,
                            CreadaEn = hace5,
                            AplicadaEn = hace5.AddDays(1)
                        });
                }

                if (adminId != Guid.Empty)
                {
                    db.SolicitudesPermiso.Add(new SolicitudPermiso
                    {
                        SolicitanteId = adminId,
                        Operacion = Operaciones.ReportesSolicitudesPorEstado,
                        Estado = EstadoSolicitud.Pendiente,
                        CreadaEn = hace5
                    });
                }

                await db.SaveChangesAsync(cancelacion);
                logger.LogInformation("Histórico de solicitudes sembrado para el reporte por estado.");
            }
        }
    }

    private static Prestamo PrestamoHistorico(
        Guid socioId,
        Guid ejemplarId,
        DateTimeOffset resueltoEn,
        DateTimeOffset fechaLimite)
        => new()
        {
            SocioId = socioId,
            EjemplarId = ejemplarId,
            Estado = EstadoPrestamo.Devuelto,
            SolicitadoEn = resueltoEn.AddDays(-3),
            EntregadoEn = resueltoEn.AddDays(-2),
            ResueltoEn = resueltoEn,
            FechaLimite = fechaLimite
        };

    /// <summary>
    /// Construye el usuario sembrado con el mismo hash con sal del registro, o
    /// devuelve <see langword="null"/> si falta el correo, falta la contraseña o
    /// ésta no cumple la política (RF-CA-14): sembrar una cuenta inválida sería
    /// dejarla creada sin poder usarse.
    /// </summary>
    private static Usuario? ConstruirUsuario(
        IPasswordHasher<Usuario> hasher,
        string nombre,
        string? correo,
        string? contrasena,
        Rol rol,
        DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(correo)
            || string.IsNullOrWhiteSpace(contrasena)
            || !PoliticaDeContrasenas.Cumple(contrasena))
        {
            return null;
        }

        var usuario = new Usuario
        {
            // Ya viene activo: es semilla de demostración, no un registro que
            // deba pasar por el enlace de un solo uso.
            Activo = true,
            Rol = rol,
            Nombre = nombre,
            Correo = correo.Trim().ToLowerInvariant(),
            CreadoEn = ahora,
            PasswordCambiadoEn = ahora
        };

        usuario.PasswordHash = hasher.HashPassword(usuario, contrasena);
        return usuario;
    }
}
