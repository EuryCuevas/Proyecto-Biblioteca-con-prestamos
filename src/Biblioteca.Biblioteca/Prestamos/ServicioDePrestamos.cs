using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Nucleo.Notificacion;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Biblioteca.Prestamos;

public sealed class ServicioDePrestamos(
    IDbContextFactory<BibliotecaDbContext> fabrica,
    IServicioDePermisos servicioDePermisos,
    IProveedorDeTasaDeCambio proveedorDeTasa,
    IPublicaNotificacion? publicador = null) : IServicioDePrestamos
{
    // Enganche de la pieza 4: las pruebas anteriores siguen funcionando sin
    // configurar notificaciones; el host inyecta el motor real (RF-NOT-03).
    private readonly IPublicaNotificacion notificador = publicador ?? SumideroDeNotificacion.Instancia;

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

        // La disponibilidad se deriva de los préstamos vivos: no hay columna
        // «Disponible» (ver Ejemplar). Se comprueba aquí para responder con el
        // rechazo controlado; el índice único UX_Prestamo_EjemplarVivo queda de
        // garantía contra dos solicitudes simultáneas (RD-07).
        var enUso = await db.Prestamos.AnyAsync(
            p => p.EjemplarId == ejemplarId
                && (p.Estado == EstadoPrestamo.Solicitado || p.Estado == EstadoPrestamo.Activo),
            cancelacion);

        if (enUso)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.ejemplarNoDisponible",
                "El ejemplar ya tiene un préstamo vivo: no se puede pedir hasta que se devuelva o se resuelva.");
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

        await notificador.PublicarAsync(
            new DatosDeNotificacion(
                prestamo.SocioId,
                "prestamo.aprobado",
                "Préstamo aprobado",
                "Tu préstamo fue aprobado. Puedes recoger el ejemplar en la biblioteca.",
                prestamo.Id),
            cancelacion);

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

        // ---- La multa del préstamo perdido --------------------------------
        // El costo de reposición del ejemplar, en USD, convertido a pesos con la
        // tasa del día que entrega la API externa. Todo se calcula ANTES de
        // tocar el estado: si algo falta, el préstamo queda como estaba.
        var ejemplar = await db.Ejemplares
            .AsNoTracking()
            .Include(e => e.Recurso)
            .FirstOrDefaultAsync(e => e.Id == prestamo.EjemplarId, cancelacion);

        var costoUsd = ejemplar?.Recurso?.CostoReposicionUsd;
        if (costoUsd is null)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.costoDeReposicionAusente",
                "El ejemplar no tiene costo de reposición registrado; la multa no puede calcularse.");
        }

        var tasa = await proveedorDeTasa.ObtenerAsync("USD", "DOP", cancelacion);
        if (tasa is null)
        {
            // Sin clave definida o con la API caída: rechazo controlado con un
            // mensaje comprensible (RD-07, RD-08). El préstamo NO cambia de
            // estado y el resto del proyecto sigue funcionando.
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.tasaNoDisponible",
                "La multa no pudo calcularse: el servicio de tasas de cambio no está disponible. Inténtelo más tarde.");
        }

        prestamo.Estado = EstadoPrestamo.Perdido;
        prestamo.Motivo = motivo.Trim();
        prestamo.ResueltoEn = DateTimeOffset.UtcNow;
        prestamo.MultaUsd = costoUsd.Value;
        prestamo.TasaUsada = tasa.Valor;
        prestamo.MultaDop = Math.Round(costoUsd.Value * tasa.Valor, 2);
        prestamo.MultaCalculadaEn = DateTimeOffset.UtcNow;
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

        // Misma regla que SolicitarAsync: la disponibilidad se deriva de los
        // préstamos vivos y el rechazo es controlado (RD-07), no un error de base.
        var enUso = db.Prestamos.Any(
            p => p.EjemplarId == ejemplarId
                && (p.Estado == EstadoPrestamo.Solicitado || p.Estado == EstadoPrestamo.Activo));

        if (enUso)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.ejemplarNoDisponible",
                "El ejemplar ya tiene un préstamo vivo: no se puede pedir hasta que se devuelva o se resuelva.");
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