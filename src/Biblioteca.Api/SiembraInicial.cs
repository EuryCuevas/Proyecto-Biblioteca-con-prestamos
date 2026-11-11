using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Entidades;
using Biblioteca.Identidad.Password;
using Biblioteca.Identidad.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Api;

/// <summary>
/// Siembra el primer Administrador, un socio de demostración y el catálogo mínimo
/// para operar el negocio —SÓLO cuando la base está vacía.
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

                logger.LogInformation("Catálogo de demostración sembrado (ejemplar {Ejemplar}).", EjemplarDemoId);
            }

            await db.SaveChangesAsync(cancelacion);
        }
    }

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
