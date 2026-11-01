using Biblioteca.Nucleo.Errores;

namespace Biblioteca.Biblioteca.Prestamos;

public interface IServicioDePrestamos
{
    Task<Prestamo> SolicitarAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default);
    Task<Prestamo> AprobarAsync(Guid prestamoId, Guid administradorId, CancellationToken cancelacion = default);
    Task<Prestamo> RechazarAsync(Guid prestamoId, Guid administradorId, string motivo, CancellationToken cancelacion = default);
    Task<Prestamo> DevolverAsync(Guid prestamoId, Guid usuarioId, CancellationToken cancelacion = default);
    Task<Prestamo> DeclararPerdidoAsync(Guid prestamoId, Guid administradorId, string motivo, CancellationToken cancelacion = default);
    Task<Prestamo> SolicitarEspecialAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default);
}