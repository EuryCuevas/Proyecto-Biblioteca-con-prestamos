namespace Biblioteca.Nucleo.Auditoria;

/// <summary>
/// Implementación neutra del puerto para las pruebas anteriores que construyen los
/// services sin auditoría. La API registra la Pieza 6, así que en producción nunca se usa.
/// </summary>
public sealed class AuditoriaNula : IPublicaAuditoria
{
    public static readonly AuditoriaNula Instancia = new();

    private AuditoriaNula()
    {
    }

    public Task PublicarAsync(EntradaAuditoria entrada, CancellationToken cancelacion = default)
        => Task.CompletedTask;
}
