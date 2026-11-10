using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Correo.Persistencia;
using Biblioteca.Documentos;
using Biblioteca.Documentos.Persistencia;
using Biblioteca.Identidad.Persistencia;
using Biblioteca.Permisos.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Api;

/// <summary>Aplica las migraciones de las cinco piezas al arrancar la API.</summary>
public static class ExtensionesDeMigracion
{
    public static async Task AplicarMigracionesAsync(IServiceProvider servicios)
    {
        await using var servicio = servicios.CreateAsyncScope();

        // Cada contexto es de una pieza distinta, con su propia carpeta de migraciones.
        // Se aplican en orden para que las claves foráneas entre piezas tengan sentido.
        var identidad = servicio.ServiceProvider.GetRequiredService<IdentidadDbContext>();
        await identidad.Database.MigrateAsync();

        var correo = servicio.ServiceProvider.GetRequiredService<CorreoDbContext>();
        await correo.Database.MigrateAsync();

        var biblioteca = servicio.ServiceProvider.GetRequiredService<BibliotecaDbContext>();
        await biblioteca.Database.MigrateAsync();

        var permisos = servicio.ServiceProvider.GetRequiredService<PermisosDbContext>();
        await permisos.Database.MigrateAsync();

        var documentos = servicio.ServiceProvider.GetRequiredService<DocumentosDbContext>();
        await documentos.Database.MigrateAsync();
    }
}