namespace Biblioteca.Biblioteca.Catalogo;

/// <summary>
/// Consultas de sólo lectura del catálogo. La disponibilidad no es una columna:
/// se deriva de los préstamos vivos, exactamente como en la regla de solicitud.
/// </summary>
public interface IServicioDeCatalogo
{
    /// <summary>
    /// Lista los recursos activos con el número de copias y cuántas están libres.
    /// </summary>
    /// <param name="texto">Filtro opcional por título, autor, ISBN o género.</param>
    /// <param name="soloDisponibles">Si es cierto, omite los recursos sin copias libres.</param>
    Task<IReadOnlyList<ResumenDeRecurso>> ListarRecursosAsync(
        string? texto = null,
        bool soloDisponibles = false,
        CancellationToken cancelacion = default);

    /// <summary>
    /// Lista las copias de un recurso activo. Un recurso inexistente o retirado
    /// se rechaza con <c>catalogo.recursoNoExiste</c>.
    /// </summary>
    Task<IReadOnlyList<ResumenDeEjemplar>> ListarEjemplaresAsync(
        Guid recursoId,
        CancellationToken cancelacion = default);
}

/// <summary>Fila de catálogo con los conteos que necesita la pantalla de préstamos.</summary>
public sealed record ResumenDeRecurso(
    Guid Id,
    string Titulo,
    string Autor,
    string? Isbn,
    string? Editorial,
    short? AnioPublicacion,
    string? Genero,
    decimal? CostoReposicionUsd,
    int EjemplaresTotales,
    int EjemplaresDisponibles);

/// <summary>Copia física y si puede prestarse en este momento.</summary>
public sealed record ResumenDeEjemplar(
    Guid Id,
    string Codigo,
    bool Retirado,
    bool Disponible);
