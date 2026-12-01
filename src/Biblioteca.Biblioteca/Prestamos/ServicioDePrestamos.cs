using System.Linq.Expressions;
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
    IPublicaNotificacion? publicador = null,
    TimeProvider? reloj = null) : IServicioDePrestamos
{
    // Enganche de la pieza 4: las pruebas anteriores siguen funcionando sin
    // configurar notificaciones; el host inyecta el motor real (RF-NOT-03).
    private readonly IPublicaNotificacion notificador = publicador ?? SumideroDeNotificacion.Instancia;

    // Todo instante del negocio sale de este reloj, para poder sustituirlo en
    // las pruebas y para que la fecha límite y la auditoría usen el mismo ahora.
    private readonly TimeProvider reloj = reloj ?? TimeProvider.System;

    public async Task<Prestamo> SolicitarAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == socioId, cancelacion);
        if (socio is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.socioNoExiste", "El socio no existe.");
        }

        if (!socio.Activo)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.socioInactivo",
                "El socio está inactivo y no puede solicitar préstamos.");
        }

        var ejemplar = await db.Ejemplares.FirstOrDefaultAsync(e => e.Id == ejemplarId, cancelacion);
        if (ejemplar is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.ejemplarNoExiste", "El ejemplar no existe.");
        }

        if (ejemplar.Retirado)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.ejemplarNoDisponible",
                "El ejemplar fue retirado del catálogo y no puede prestarse.");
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
            SolicitadoEn = reloj.GetUtcNow()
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

        // Condiciones explícitas de la transición Solicitado → Activo. No basta
        // con que la arista exista: el socio debe estar activo, dentro de su cupo
        // y sin préstamos vencidos, y la copia debe seguir siendo prestable y no
        // estar retenida por otro préstamo vivo.
        var ahora = reloj.GetUtcNow();
        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == prestamo.SocioId, cancelacion);
        if (socio is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.socioNoExiste", "El socio no existe.");
        }

        if (!socio.Activo)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.socioInactivo",
                "El socio está inactivo; el préstamo no puede aprobarse.");
        }

        var vivos = await db.Prestamos.CountAsync(
            p => p.SocioId == socio.Id
                && p.Id != prestamo.Id
                && (p.Estado == EstadoPrestamo.Solicitado || p.Estado == EstadoPrestamo.Activo),
            cancelacion);

        if (vivos >= socio.LimitePrestamosSimultaneos)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.cupoAgotado",
                "El socio alcanzó su límite de préstamos vivos; el préstamo no puede aprobarse.");
        }

        var vencidos = await db.Prestamos.CountAsync(
            p => p.SocioId == socio.Id
                && p.Id != prestamo.Id
                && p.Estado == EstadoPrestamo.Activo
                && p.FechaLimite != null
                && p.FechaLimite < ahora,
            cancelacion);

        if (vencidos >= socio.LimitePrestamosVencidos)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.prestamosVencidos",
                "El socio tiene préstamos vencidos; el préstamo no puede aprobarse.");
        }

        var ejemplar = await db.Ejemplares.FirstOrDefaultAsync(e => e.Id == prestamo.EjemplarId, cancelacion);
        if (ejemplar is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.ejemplarNoExiste", "El ejemplar no existe.");
        }

        if (ejemplar.Retirado)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.ejemplarNoDisponible",
                "El ejemplar fue retirado del catálogo; el préstamo no puede aprobarse.");
        }

        var otroPrestamoVivo = await db.Prestamos.AnyAsync(
            p => p.EjemplarId == prestamo.EjemplarId
                && p.Id != prestamo.Id
                && (p.Estado == EstadoPrestamo.Solicitado || p.Estado == EstadoPrestamo.Activo),
            cancelacion);

        if (otroPrestamoVivo)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.ejemplarNoDisponible",
                "El ejemplar está retenido por otro préstamo vivo; el préstamo no puede aprobarse.");
        }

        prestamo.Estado = EstadoPrestamo.Activo;
        prestamo.EntregadoEn = ahora;
        prestamo.FechaLimite = ahora.AddDays(14);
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
        prestamo.ResueltoEn = reloj.GetUtcNow();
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

        // La tabla declara «Estándar (dueño)»: no basta con tener sesión, hay que
        // ser el socio del préstamo. Se comprueba antes de tocar el estado.
        if (prestamo.SocioId != usuarioId)
        {
            throw ExcepcionDominio.NoAutorizado(
                "prestamo.noEsDueno",
                "Sólo el socio dueño del préstamo puede devolverlo.");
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
        prestamo.ResueltoEn = reloj.GetUtcNow();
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
            throw ExcepcionDominio.Validacion("prestamo.motivoRequerido", "El motivo es obligatorio.");
        }

        var ahora = reloj.GetUtcNow();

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
        prestamo.ResueltoEn = ahora;
        prestamo.MultaUsd = costoUsd.Value;
        prestamo.TasaUsada = tasa.Valor;
        prestamo.MultaDop = Math.Round(costoUsd.Value * tasa.Valor, 2);
        prestamo.MultaCalculadaEn = ahora;
        await db.SaveChangesAsync(cancelacion);
        return prestamo;
    }

    public async Task<Prestamo> SolicitarEspecialAsync(Guid socioId, Guid ejemplarId, CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);

        var socio = await db.Socios.FirstOrDefaultAsync(s => s.Id == socioId, cancelacion);
        if (socio is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.socioNoExiste", "El socio no existe.");
        }

        if (!socio.Activo)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.socioInactivo",
                "El socio está inactivo y no puede solicitar préstamos.");
        }

        var ejemplar = await db.Ejemplares.FirstOrDefaultAsync(e => e.Id == ejemplarId, cancelacion);
        if (ejemplar is null)
        {
            throw ExcepcionDominio.Validacion("prestamo.ejemplarNoExiste", "El ejemplar no existe.");
        }

        if (ejemplar.Retirado)
        {
            throw ExcepcionDominio.ReglaDeNegocio(
                "prestamo.ejemplarNoDisponible",
                "El ejemplar fue retirado del catálogo y no puede prestarse.");
        }

        // Misma regla que SolicitarAsync: la disponibilidad se deriva de los
        // préstamos vivos y el rechazo es controlado (RD-07), no un error de base.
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

        // Operación que requiere un permiso concedido por Gestión de Permisos
        var operaciones = await servicioDePermisos.OperacionesDeAsync(socioId, cancelacion);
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
            SolicitadoEn = reloj.GetUtcNow()
        };

        db.Prestamos.Add(prestamo);
        await db.SaveChangesAsync(cancelacion);
        return prestamo;
    }

    public async Task<IReadOnlyList<ResumenDePrestamo>> ListarMiosAsync(
        Guid socioId,
        EstadoPrestamo? estado = null,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        return await Consulta(db, p => p.SocioId == socioId, estado)
            .ToListAsync(cancelacion);
    }

    public async Task<IReadOnlyList<ResumenDePrestamo>> ListarAsync(
        EstadoPrestamo? estado = null,
        CancellationToken cancelacion = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(cancelacion);
        return await Consulta(db, _ => true, estado)
            .ToListAsync(cancelacion);
    }

    /// <summary>
    /// Proyección única de las lecturas. No expone la entidad ni sus navegaciones,
    /// y la resolución del título y del código la hace la base en la misma consulta.
    /// </summary>
    private static IQueryable<ResumenDePrestamo> Consulta(
        BibliotecaDbContext db,
        Expression<Func<Prestamo, bool>> filtro,
        EstadoPrestamo? estado)
    {
        var consulta = db.Prestamos
            .AsNoTracking()
            .Where(filtro);

        if (estado is not null)
        {
            consulta = consulta.Where(p => p.Estado == estado.Value);
        }

        return consulta
            .OrderByDescending(p => p.SolicitadoEn)
            .Select(p => new ResumenDePrestamo(
                p.Id,
                p.SocioId,
                p.Socio!.NumeroSocio,
                p.EjemplarId,
                p.Ejemplar!.Codigo,
                p.Ejemplar.RecursoId,
                p.Ejemplar.Recurso!.Titulo,
                p.Estado,
                p.SolicitadoEn,
                p.EntregadoEn,
                p.ResueltoEn,
                p.FechaLimite,
                p.Motivo,
                p.MultaUsd,
                p.TasaUsada,
                p.MultaDop,
                p.MultaCalculadaEn));
    }
}
