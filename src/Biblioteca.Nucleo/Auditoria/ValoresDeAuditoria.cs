using System.Text.Json;

namespace Biblioteca.Nucleo.Auditoria;

/// <summary>
/// Construye los campos <c>ValorAnterior</c> y <c>ValorNuevo</c> de una entrada de
/// auditoría como JSON de claves explícitas. Al usar una lista blanca de nombres se
/// evita que un objeto de dominio filtre contraseñas, hashes, tokens o códigos (RF-AUD-05).
/// </summary>
public static class ValoresDeAuditoria
{
    public static string Par(string clave, object? valor)
        => Pares((clave, valor));

    public static string Pares(params (string Clave, object? Valor)[] pares)
    {
        var datos = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (clave, valor) in pares)
        {
            datos[clave] = valor;
        }

        return JsonSerializer.Serialize(datos);
    }
}
