using Biblioteca.Correo.Entidades;
using Biblioteca.Correo.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Correo;

/// <summary>
/// Lectura de la cola de correo. Existe para que el Administrador pueda ver qué
/// quedó encolado —en el contenedor no hay SMTP ni acceso a la base, y sin esta
/// consulta no habría forma de recuperar un enlace de activación o un código de
/// recuperación— sin que la operación de negocio deje de ser «encolar y seguir»
/// (RF-NOT-08).
/// </summary>
/// <remarks>
/// Es de sólo lectura: no cambia estados, no entrega, no borra. El envío sigue
/// siendo cosa del proceso independiente (RF-NOT-09).
/// </remarks>
public interface IConsultaDeCorreo
{
    /// <summary>Los últimos correos encolados, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<CorreoEnCola>> UltimosAsync(int cantidad, CancellationToken cancelacion = default);
}

public sealed class ConsultaDeCorreo(IDbContextFactory<CorreoDbContext> fabrica) : IConsultaDeCorreo
{
    private const int Maximo = 100;

    public async Task<IReadOnlyList<CorreoEnCola>> UltimosAsync(
        int cantidad,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        return await db.CorreosEnCola
            .AsNoTracking()
            .OrderByDescending(c => c.CreadoEn)
            .Take(Math.Clamp(cantidad, 1, Maximo))
            .ToListAsync(cancelacion);
    }
}
