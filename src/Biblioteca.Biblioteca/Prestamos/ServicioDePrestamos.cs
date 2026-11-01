using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Biblioteca.Prestamos;

public sealed class ServicioDePrestamos(
    IDbContextFactory<BibliotecaDbContext> fabrica,
    IServicioDePermisos servicioDePermisos) : IServicioDePrestamos
{
    public async Task<Prestamo> SolicitarAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == socioId, cancelacion);
        if (socio is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.socioNoExiste", "El socio no existe.");
        }

        var ejemplar = await db.Ejemplares.FirstOrDefaultAsync(e => e.Id == ejemplarId, cancelacion);
        if (ejemplar is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.ejemplarNoExiste", "El ejemplar no existe.");
        }

        var prestamo = new Prestamo
        {
            Id = Guid.NewGuid(),
            SocioId = socioId,
            EjemplarId = ejemplarId,
            Estado = EstadosPrestamo.Inicial,
            SolicitadoEn = DateTimeOffset.UtcNow
        };

        db.Prestamos.Add(prestamo);
        await db.SaveChangesAsync(cancelacion);
        return prestamo;
    }

    public async Task<Prestamo> AprobarAsync(Guid prestamoId, Guid administradorId, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var prestamo = await db.Prestamos.FirstOrDefaultAsync(p => p.Id == prestamoId, cancelacion);
        if (prestamo is null)
        {
            throw ExcepcionDominio.NoEncontrado("prestamo.noEncontrado", "El préstamo no existe.");
        }

        if (EstadosPrestamo.EsTerminal(prestamo.Estado))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Activo));
        }

        if (!TransicionesPrestamo.EsPermitida(prestamo.Estado, EstadoPrestamo.Activo))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Activo));
        }

        if (!TransicionesPrestamo.PuedeOcurrir(prestamo.Estado, EstadoPrestamo.Activo))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Activo));
        }

        prestamo.Estado = EstadoPrestamo.Activo;
        prestamo.EntregadoEn = DateTimeOffset.UtcNow;
        prestamo.FechaLimite = DateTimeOffset.UtcNow.AddDays(14);
        await db.SaveChangesAsync(cancelacion);
        return prestamo;
    }

    public async Task<Prestamo> RechazarAsync(Guid prestamoId, Guid administradorId, string motivo, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var prestamo = await db.Prestamos.FirstOrDefaultAsync(p => p.Id == prestamoId, cancelacion);
        if (prestamo is null)
        {
            throw ExcepcionDominio.NoEncontrado("prestamo.noEncontrado", "El préstamo no existe.");
        }

        if (EstadosPrestamo.EsTerminal(prestamo.Estado))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Rechazado));
        }

        if (!TransicionesPrestamo.EsPermitida(prestamo.Estado, EstadoPrestamo.Rechazado))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Rechazado));
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw ExcepcionDominio.Validacion("prestamo.motivoRequerido", "El motivo es obligatorio.");
        }

        prestamo.Estado = EstadoPrestamo.Rechazado;
        prestamo.Motivo = motivo.Trim();
        prestamo.ResueltoEn = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancelacion);
        return prestamo;
    }

    public async Task<Prestamo> DevolverAsync(Guid prestamoId, Guid usuarioId, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var prestamo = await db.Prestamos.FirstOrDefaultAsync(p => p.Id == prestamoId, cancelacion);
        if (prestamo is null)
        {
            throw ExcepcionDominio.NoEncontrado("prestamo.noEncontrado", "El préstamo no existe.");
        }

        if (EstadosPrestamo.EsTerminal(prestamo.Estado))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Devuelto));
        }

        if (!TransicionesPrestamo.EsPermitida(prestamo.Estado, EstadoPrestamo.Devuelto))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Devuelto));
        }

        prestamo.Estado = EstadoPrestamo.Devuelto;
        prestamo.ResueltoEn = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancelacion);
        return prestamo;
    }

    public async Task<Prestamo> DeclararPerdidoAsync(Guid prestamoId, Guid administradorId, string motivo, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        var prestamo = await db.Prestamos.FirstOrDefaultAsync(p => p.Id == prestamoId, cancelacion);
        if (prestamo is null)
        {
            throw ExcepcionDominio.NoEncontrado("prestamo.noEncontrado", "El préstamo no existe.");
        }

        if (EstadosPrestamo.EsTerminal(prestamo.Estado))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Perdido));
        }

        if (!TransicionesPrestamo.EsPermitida(prestamo.Estado, EstadoPrestamo.Perdido))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.transicionProhibida", TransicionesPrestamo.MensajeDeRechazo(prestamo.Estado, EstadoPrestamo.Perdido));
        }

        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw ExcepcionDominio.Validacion("prestamo.motivoRequerido", "El motivo is obligatorio.");
        }

        prestamo.Estado = EstadoPrestamo.Perdido;
        prestamo.Motivo = motivo.Trim();
        prestamo.ResueltoEn = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancelacion);
        return prestamo;
    }

    public async Task<Prestamo> SolicitarEspecialAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default)
    {
        var db = fabrica.CreateDbContext();

        var socio = db.Socios.FirstOrDefault(s => s.Id == socioId);
        if (socio is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.socioNoExiste", "El socio no existe.");
        }

        var ejemplar = db.Ejemplares.FirstOrDefault(e => e.Id == ejemplarId);
        if (ejemplar is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.ejemplarNoExiste", "El ejemplar no existe.");
        }

        // Operación que requiere un permiso concedido por Gestión de Permisos
        var operaciones = servicioDePermisos.OperacionesDeAsync(socioId, cancelacion).GetAwaiter().GetResult();
        if (!operaciones.Contains("prestamos.especial"))
        {
            throw ExcepcionDominio.ReglaDeNegocio("prestamo.permisoRequerido", "Se requiere permiso aprobado para solicitar préstamo especial.");
        }

        var prestamo = new Prestamo
        {
            Id = Guid.NewGuid(),
            SocioId = socioId,
            EjemplarId = ejemplarId,
            Estado = EstadosPrestamo.Inicial,
            SolicitadoEn = DateTimeOffset.UtcNow
        };

        db.Prestamos.Add(prestamo);
        db.SaveChanges();
        return prestamo;
    }
}