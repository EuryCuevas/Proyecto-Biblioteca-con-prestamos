namespace Biblioteca.Biblioteca.Socios;

/// <summary>
/// Inscripción de los usuarios del Core como socios de la biblioteca.
///
/// La identidad (nombre, correo y rol) sigue viviendo en el Core; esta pieza sólo
/// guarda el número de socio, la fecha de alta, el estado y los cupos. El host
/// crea el socio de forma perezosa al abrir sesión, para que una cuenta recién
/// registrada pueda usar el módulo de préstamos sin un paso manual en SQL.
/// </summary>
public interface IServicioDeSocios
{
    /// <summary>
    /// Devuelve el socio del usuario y, si todavía no existe, lo crea.
    ///
    /// Es idempotente: dos logins simultáneos no duplican la inscripción. El
    /// identificador del socio coincide con el del usuario porque es el que usan
    /// los préstamos para referirse al socio.
    /// </summary>
    Task<ResumenDeSocio> AsegurarAsync(Guid usuarioId, CancellationToken cancelacion = default);

    /// <summary>Obtiene el socio del usuario, o <see langword="null"/> si no existe.</summary>
    Task<ResumenDeSocio?> ObtenerPorUsuarioAsync(Guid usuarioId, CancellationToken cancelacion = default);

    /// <summary>Lista todos los socios para la consulta administrativa.</summary>
    Task<IReadOnlyList<ResumenDeSocio>> ListarAsync(CancellationToken cancelacion = default);
}

/// <summary>Datos de un socio que puede ver el host, sin navegaciones del ORM.</summary>
public sealed record ResumenDeSocio(
    Guid Id,
    Guid UsuarioId,
    string NumeroSocio,
    DateTimeOffset AltaEn,
    bool Activo,
    byte LimitePrestamosSimultaneos,
    byte LimitePrestamosVencidos);
