namespace Biblioteca.Biblioteca.Prestamos;

public interface IServicioDePrestamos
{
    Task<Prestamo> SolicitarAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default);
    Task<Prestamo> AprobarAsync(Guid prestamoId, Guid administradorId, CancellationToken cancelacion = default);
    Task<Prestamo> RechazarAsync(Guid prestamoId, Guid administradorId, string motivo, CancellationToken cancelacion = default);
    Task<Prestamo> DevolverAsync(Guid prestamoId, Guid usuarioId, CancellationToken cancelacion = default);
    Task<Prestamo> DeclararPerdidoAsync(Guid prestamoId, Guid administradorId, string motivo, CancellationToken cancelacion = default);
    Task<Prestamo> SolicitarEspecialAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default);

    /// <summary>
    /// Préstamos del socio autenticado, del más reciente al más antiguo. El
    /// filtro por estado es opcional y lo aplica el servicio, no el controlador.
    /// </summary>
    Task<IReadOnlyList<ResumenDePrestamo>> ListarMiosAsync(
        Guid socioId,
        EstadoPrestamo? estado = null,
        CancellationToken cancelacion = default);

    /// <summary>Préstamos de todos los socios para la consulta administrativa.</summary>
    Task<IReadOnlyList<ResumenDePrestamo>> ListarAsync(
        EstadoPrestamo? estado = null,
        CancellationToken cancelacion = default);
}

/// <summary>
/// Fila de préstamo con el título y el código de la copia ya resueltos. Evita
/// serializar las navegaciones del ORM y le da al frontend lo que muestra la
/// pantalla sin consultas adicionales.
/// </summary>
public sealed record ResumenDePrestamo(
    Guid Id,
    Guid SocioId,
    string NumeroSocio,
    Guid EjemplarId,
    string EjemplarCodigo,
    Guid RecursoId,
    string RecursoTitulo,
    EstadoPrestamo Estado,
    DateTimeOffset SolicitadoEn,
    DateTimeOffset? EntregadoEn,
    DateTimeOffset? ResueltoEn,
    DateTimeOffset? FechaLimite,
    string? Motivo,
    decimal? MultaUsd,
    decimal? TasaUsada,
    decimal? MultaDop,
    DateTimeOffset? MultaCalculadaEn);
