using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Nucleo.Errores;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Biblioteca.Catalogo;

/// <summary>
/// Lecturas del catálogo para la API y el frontend. No crea ni modifica recursos:
/// el catálogo se administra por siembra o por base, fuera del alcance de esta
/// entrega.
/// </summary>
public sealed class ServicioDeCatalogo(
    IDbContextFactory<BibliotecaDbContext> fabrica) : IServicioDeCatalogo
{
    public async Task<IReadOnlyList<ResumenDeRecurso>> ListarRecursosAsync(
        string? texto = null,
        bool soloDisponibles = false,
        CancellationToken cancelacion = default)
    {
        var busqueda = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var consulta = db.Recursos
            .AsNoTracking()
            .Where(r => r.Activo);

        if (busqueda is not null)
        {
            consulta = consulta.Where(r =>
                r.Titulo.Contains(busqueda) ||
                r.Autor.Contains(busqueda) ||
                (r.Isbn != null && r.Isbn.Contains(busqueda)) ||
                (r.Genero != null && r.Genero.Contains(busqueda)));
        }

        var filas = await consulta
            .OrderBy(r => r.Titulo)
            .Select(r => new ResumenDeRecurso(
                r.Id,
                r.Titulo,
                r.Autor,
                r.Isbn,
                r.Editorial,
                r.AnioPublicacion,
                r.Genero,
                r.CostoReposicionUsd,
                r.Ejemplares.Count(e => !e.Retirado),
                r.Ejemplares.Count(e =>
                    !e.Retirado &&
                    !e.Prestamos.Any(p =>
                        p.Estado == EstadoPrestamo.Solicitado ||
                        p.Estado == EstadoPrestamo.Activo))))
            .ToListAsync(cancelacion);

        return soloDisponibles
            ? filas.Where(f => f.EjemplaresDisponibles > 0).ToList()
            : filas;
    }

    public async Task<IReadOnlyList<ResumenDeEjemplar>> ListarEjemplaresAsync(
        Guid recursoId,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var existe = await db.Recursos
            .AsNoTracking()
            .AnyAsync(r => r.Id == recursoId && r.Activo, cancelacion);

        if (!existe)
        {
            throw ExcepcionDominio.NoEncontrado(
                "catalogo.recursoNoExiste",
                "El recurso no existe o fue retirado del catálogo.");
        }

        return await db.Ejemplares
            .AsNoTracking()
            .Where(e => e.RecursoId == recursoId)
            .OrderBy(e => e.Codigo)
            .Select(e => new ResumenDeEjemplar(
                e.Id,
                e.Codigo,
                e.Retirado,
                !e.Retirado &&
                !e.Prestamos.Any(p =>
                    p.Estado == EstadoPrestamo.Solicitado ||
                    p.Estado == EstadoPrestamo.Activo)))
            .ToListAsync(cancelacion);
    }
}
