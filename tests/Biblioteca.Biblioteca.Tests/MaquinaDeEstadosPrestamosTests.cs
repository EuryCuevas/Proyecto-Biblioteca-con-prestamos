using Biblioteca.Biblioteca.Catalogo;
using Biblioteca.Biblioteca.Persistencia;
using Biblioteca.Biblioteca.Prestamos;
using Biblioteca.Biblioteca.Socios;
using Biblioteca.Nucleo.Errores;
using Biblioteca.Permisos.Solicitudes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;

namespace Biblioteca.Biblioteca.Tests;

/// <summary>
/// Pruebas de la máquina de estados del módulo de negocio.
///
/// Cada prueba se divide en tres fases explícitas: Preparar, Actuar y Verificar.
/// Las transiciones prohibidas se ejercitan llamando a la operación real del
/// servicio y se comprueba el estado persistido en un contexto nuevo; no basta
/// con consultar la tabla de transiciones.
/// </summary>
public class MaquinaDeEstadosPrestamosTests
{
    [Fact]
    public void RF_NEG_03_Estados_declarados_en_un_solo_lugar()
    {
        // Preparar
        var esperados = new[]
        {
            EstadoPrestamo.Solicitado,
            EstadoPrestamo.Activo,
            EstadoPrestamo.Devuelto,
            EstadoPrestamo.Rechazado,
            EstadoPrestamo.Perdido
        };

        // Actuar
        var declarados = EstadosPrestamo.Todos;

        // Verificar
        Assert.Equal(5, declarados.Count);
        Assert.Equal(esperados, declarados);
        Assert.Equal(EstadoPrestamo.Solicitado, EstadosPrestamo.Inicial);
    }

    [Fact]
    public async Task RF_NEG_04_Prohibida_Solicitado_a_Devuelto_se_rechaza_y_estado_persistido_no_cambia()
    {
        // Preparar
        var opciones = Opciones("prohibida-solicitado-devuelto");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Solicitado);
        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.DevolverAsync(datos.PrestamoId!.Value, datos.SocioId));

        // Verificar
        Assert.Equal(TipoError.ReglaDeNegocio, excepcion.Tipo);
        Assert.Equal("prestamo.transicionProhibida", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Solicitado, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Prohibida_Devuelto_a_Activo_se_rechaza_y_estado_persistido_no_cambia()
    {
        // Preparar
        var opciones = Opciones("prohibida-devuelto-activo");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Devuelto);
        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal(TipoError.ReglaDeNegocio, excepcion.Tipo);
        Assert.Equal("prestamo.transicionProhibida", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Devuelto, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Prohibida_Rechazado_a_Activo_se_rechaza_y_estado_persistido_no_cambia()
    {
        // Preparar
        var opciones = Opciones("prohibida-rechazado-activo");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Rechazado);
        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal(TipoError.ReglaDeNegocio, excepcion.Tipo);
        Assert.Equal("prestamo.transicionProhibida", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Rechazado, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Prohibida_Perdido_a_Activo_se_rechaza_y_estado_persistido_no_cambia()
    {
        // Preparar
        var opciones = Opciones("prohibida-perdido-activo");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Perdido);
        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal(TipoError.ReglaDeNegocio, excepcion.Tipo);
        Assert.Equal("prestamo.transicionProhibida", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Perdido, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public void RF_NEG_05_Desde_estado_terminal_no_sale_ninguna_transicion()
    {
        // Preparar
        var estados = new[]
        {
            EstadoPrestamo.Devuelto,
            EstadoPrestamo.Rechazado,
            EstadoPrestamo.Perdido
        };

        // Actuar
        var transicionesDesdeTerminales = TransicionesPrestamo.Permitidas
            .Where(t => estados.Contains(t.Desde))
            .ToList();

        // Verificar
        foreach (var estado in estados)
        {
            Assert.True(EstadosPrestamo.EsTerminal(estado));
            Assert.False(TransicionesPrestamo.PuedeOcurrir(estado, EstadoPrestamo.Activo));
        }

        Assert.Empty(transicionesDesdeTerminales);
    }

    [Fact]
    public async Task RF_NEG_02_Funcionalidad_Solicitar_crea_el_prestamo_en_Solicitado()
    {
        // Preparar
        var opciones = Opciones("solicitar");
        var datos = await PrepararAsync(opciones);
        var servicio = CrearServicio(opciones);

        // Actuar
        var creado = await servicio.SolicitarAsync(datos.SocioId, datos.EjemplarId);

        // Verificar
        Assert.Equal(EstadoPrestamo.Solicitado, creado.Estado);
        Assert.Equal(EstadoPrestamo.Solicitado, (await LeerAsync(opciones, creado.Id)).Estado);
    }

    [Fact]
    public async Task RF_NEG_02_Funcionalidad_Aprobar_pasa_de_Solicitado_a_Activo()
    {
        // Preparar
        var opciones = Opciones("aprobar");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Solicitado);
        var servicio = CrearServicio(opciones);

        // Actuar
        var aprobado = await servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid());

        // Verificar
        Assert.Equal(EstadoPrestamo.Activo, aprobado.Estado);
        var persistido = await LeerAsync(opciones, datos.PrestamoId!.Value);
        Assert.Equal(EstadoPrestamo.Activo, persistido.Estado);
        Assert.NotNull(persistido.EntregadoEn);
        Assert.NotNull(persistido.FechaLimite);
    }

    [Fact]
    public async Task RF_NEG_02_Funcionalidad_Rechazar_pasa_de_Solicitado_a_Rechazado_con_motivo()
    {
        // Preparar
        var opciones = Opciones("rechazar");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Solicitado);
        var servicio = CrearServicio(opciones);

        // Actuar
        var rechazado = await servicio.RechazarAsync(
            datos.PrestamoId!.Value,
            Guid.NewGuid(),
            "  No disponible  ");

        // Verificar
        Assert.Equal(EstadoPrestamo.Rechazado, rechazado.Estado);
        var persistido = await LeerAsync(opciones, datos.PrestamoId!.Value);
        Assert.Equal(EstadoPrestamo.Rechazado, persistido.Estado);
        Assert.Equal("No disponible", persistido.Motivo);
        Assert.NotNull(persistido.ResueltoEn);
    }

    [Fact]
    public async Task RF_NEG_02_Funcionalidad_Devolver_pasa_de_Activo_a_Devuelto_solo_para_el_dueno()
    {
        // Preparar
        var opciones = Opciones("devolver");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Activo);
        var servicio = CrearServicio(opciones);

        // Actuar
        var devuelto = await servicio.DevolverAsync(datos.PrestamoId!.Value, datos.SocioId);

        // Verificar
        Assert.Equal(EstadoPrestamo.Devuelto, devuelto.Estado);
        var persistido = await LeerAsync(opciones, datos.PrestamoId!.Value);
        Assert.Equal(EstadoPrestamo.Devuelto, persistido.Estado);
        Assert.NotNull(persistido.ResueltoEn);
    }

    [Fact]
    public async Task RF_NEG_02_Funcionalidad_DeclararPerdido_pasa_de_Activo_a_Perdido_y_congela_la_multa()
    {
        // Preparar
        var opciones = Opciones("declarar-perdido");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Activo);
        var servicio = CrearServicio(opciones);

        // Actuar
        var perdido = await servicio.DeclararPerdidoAsync(
            datos.PrestamoId!.Value,
            Guid.NewGuid(),
            "Extraviado");

        // Verificar
        Assert.Equal(EstadoPrestamo.Perdido, perdido.Estado);
        var persistido = await LeerAsync(opciones, datos.PrestamoId!.Value);
        Assert.Equal(EstadoPrestamo.Perdido, persistido.Estado);
        Assert.Equal("Extraviado", persistido.Motivo);
        Assert.Equal(45m, persistido.MultaUsd);
        Assert.Equal(63.5m, persistido.TasaUsada);
        Assert.Equal(2857.50m, persistido.MultaDop);
        Assert.NotNull(persistido.MultaCalculadaEn);
    }

    [Fact]
    public async Task RF_NEG_02_Devolver_rechaza_a_quien_no_es_dueno_y_no_cambia_el_estado()
    {
        // Preparar
        var opciones = Opciones("devolver-ajeno");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Activo);
        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.DevolverAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal(TipoError.NoAutorizado, excepcion.Tipo);
        Assert.Equal("prestamo.noEsDueno", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Activo, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Aprobar_dos_veces_se_rechaza_y_el_estado_sigue_Activo()
    {
        // Preparar
        var opciones = Opciones("aprobar-dos-veces");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Solicitado);
        var servicio = CrearServicio(opciones);
        await servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid());

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal("prestamo.transicionProhibida", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Activo, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Aprobar_rechaza_socio_inactivo_y_no_cambia_el_estado()
    {
        // Preparar
        var opciones = Opciones("aprobar-socio-inactivo");
        var datos = await PrepararAsync(opciones, EstadoPrestamo.Solicitado, socioActivo: false);
        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal("prestamo.socioInactivo", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Solicitado, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Aprobar_rechaza_cupo_agotado_y_no_cambia_el_estado()
    {
        // Preparar
        var opciones = Opciones("aprobar-cupo-agotado");
        var datos = await PrepararAsync(
            opciones,
            EstadoPrestamo.Solicitado,
            limitePrestamos: 1);

        await using (var db = new BibliotecaDbContext(opciones))
        {
            var otroEjemplar = Guid.NewGuid();
            db.Ejemplares.Add(new Ejemplar
            {
                Id = otroEjemplar,
                RecursoId = datos.RecursoId,
                Codigo = ("E-" + Guid.NewGuid().ToString("N"))[..10],
                IngresadoEn = DateTimeOffset.UtcNow
            });
            db.Prestamos.Add(new Prestamo
            {
                Id = Guid.NewGuid(),
                SocioId = datos.SocioId,
                EjemplarId = otroEjemplar,
                Estado = EstadoPrestamo.Activo,
                SolicitadoEn = DateTimeOffset.UtcNow,
                EntregadoEn = DateTimeOffset.UtcNow,
                FechaLimite = DateTimeOffset.UtcNow.AddDays(14)
            });
            await db.SaveChangesAsync();
        }

        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal("prestamo.cupoAgotado", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Solicitado, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Aprobar_rechaza_prestamos_vencidos_y_no_cambia_el_estado()
    {
        // Preparar
        var opciones = Opciones("aprobar-vencidos");
        var datos = await PrepararAsync(
            opciones,
            EstadoPrestamo.Solicitado,
            limiteVencidos: 1);

        await using (var db = new BibliotecaDbContext(opciones))
        {
            var otroEjemplar = Guid.NewGuid();
            db.Ejemplares.Add(new Ejemplar
            {
                Id = otroEjemplar,
                RecursoId = datos.RecursoId,
                Codigo = ("E-" + Guid.NewGuid().ToString("N"))[..10],
                IngresadoEn = DateTimeOffset.UtcNow
            });
            db.Prestamos.Add(new Prestamo
            {
                Id = Guid.NewGuid(),
                SocioId = datos.SocioId,
                EjemplarId = otroEjemplar,
                Estado = EstadoPrestamo.Activo,
                SolicitadoEn = DateTimeOffset.UtcNow.AddDays(-20),
                EntregadoEn = DateTimeOffset.UtcNow.AddDays(-20),
                FechaLimite = DateTimeOffset.UtcNow.AddDays(-1)
            });
            await db.SaveChangesAsync();
        }

        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal("prestamo.prestamosVencidos", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Solicitado, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public async Task RF_NEG_04_Aprobar_rechaza_ejemplar_retirado_y_no_cambia_el_estado()
    {
        // Preparar
        var opciones = Opciones("aprobar-ejemplar-retirado");
        var datos = await PrepararAsync(
            opciones,
            EstadoPrestamo.Solicitado,
            ejemplarRetirado: true);
        var servicio = CrearServicio(opciones);

        // Actuar
        var excepcion = await Assert.ThrowsAsync<ExcepcionDominio>(
            () => servicio.AprobarAsync(datos.PrestamoId!.Value, Guid.NewGuid()));

        // Verificar
        Assert.Equal("prestamo.ejemplarNoDisponible", excepcion.Codigo);
        Assert.Equal(EstadoPrestamo.Solicitado, (await LeerAsync(opciones, datos.PrestamoId!.Value)).Estado);
    }

    [Fact]
    public void RD_04_Las_transiciones_se_resuelven_en_un_solo_punto()
    {
        // Preparar
        var pares = new[]
        {
            (EstadoPrestamo.Solicitado, EstadoPrestamo.Activo),
            (EstadoPrestamo.Solicitado, EstadoPrestamo.Rechazado),
            (EstadoPrestamo.Activo, EstadoPrestamo.Devuelto),
            (EstadoPrestamo.Activo, EstadoPrestamo.Perdido)
        };

        // Actuar
        var todasPermitidas = pares.All(par => TransicionesPrestamo.PuedeOcurrir(par.Item1, par.Item2));
        var solapadas = TransicionesPrestamo.Permitidas
            .Where(t => TransicionesPrestamo.EsProhibida(t.Desde, t.Hacia))
            .ToList();

        // Verificar
        Assert.True(todasPermitidas);
        Assert.False(TransicionesPrestamo.PuedeOcurrir(EstadoPrestamo.Rechazado, EstadoPrestamo.Activo));
        Assert.Empty(solapadas);
    }

    private static DbContextOptions<BibliotecaDbContext> Opciones(string nombre) =>
        new DbContextOptionsBuilder<BibliotecaDbContext>()
            .UseInMemoryDatabase($"{nombre}-{Guid.NewGuid():N}")
            .Options;

    private static ServicioDePrestamos CrearServicio(
        DbContextOptions<BibliotecaDbContext> opciones,
        IServicioDePermisos? permisos = null) =>
        new(
            new FabricaDePrueba(opciones),
            permisos ?? new PermisosFalso(),
            new TasaFija(63.5m));

    private static async Task<Prestamo> LeerAsync(
        DbContextOptions<BibliotecaDbContext> opciones,
        Guid prestamoId)
    {
        await using var db = new BibliotecaDbContext(opciones);
        return await db.Prestamos
            .AsNoTracking()
            .SingleAsync(p => p.Id == prestamoId);
    }

    private static async Task<Datos> PrepararAsync(
        DbContextOptions<BibliotecaDbContext> opciones,
        EstadoPrestamo? estado = null,
        bool socioActivo = true,
        bool ejemplarRetirado = false,
        byte limitePrestamos = 3,
        byte limiteVencidos = 2)
    {
        var socioId = Guid.NewGuid();
        var ejemplarId = Guid.NewGuid();
        var recursoId = Guid.NewGuid();
        var prestamoId = estado is null ? (Guid?)null : Guid.NewGuid();

        await using var db = new BibliotecaDbContext(opciones);
        await db.Database.EnsureCreatedAsync();

        db.Socios.Add(new Socio
        {
            Id = socioId,
            UsuarioId = socioId,
            NumeroSocio = ("S-" + socioId.ToString("N"))[..10],
            AltaEn = DateTimeOffset.UtcNow,
            Activo = socioActivo,
            LimitePrestamosSimultaneos = limitePrestamos,
            LimitePrestamosVencidos = limiteVencidos
        });

        db.Recursos.Add(new Recurso
        {
            Id = recursoId,
            Titulo = "Clean Code",
            Autor = "Robert C. Martin",
            Activo = true,
            CostoReposicionUsd = 45m
        });

        db.Ejemplares.Add(new Ejemplar
        {
            Id = ejemplarId,
            RecursoId = recursoId,
            Codigo = ("E-" + ejemplarId.ToString("N"))[..10],
            IngresadoEn = DateTimeOffset.UtcNow,
            Retirado = ejemplarRetirado
        });

        if (prestamoId is not null)
        {
            var ahora = DateTimeOffset.UtcNow;
            db.Prestamos.Add(new Prestamo
            {
                Id = prestamoId.Value,
                SocioId = socioId,
                EjemplarId = ejemplarId,
                Estado = estado!.Value,
                SolicitadoEn = ahora,
                EntregadoEn = estado is EstadoPrestamo.Activo
                    or EstadoPrestamo.Devuelto
                    or EstadoPrestamo.Perdido
                    ? ahora
                    : null,
                FechaLimite = estado == EstadoPrestamo.Activo
                    ? ahora.AddDays(14)
                    : null,
                ResueltoEn = estado is EstadoPrestamo.Devuelto
                    or EstadoPrestamo.Rechazado
                    or EstadoPrestamo.Perdido
                    ? ahora
                    : null,
                Motivo = estado is EstadoPrestamo.Rechazado or EstadoPrestamo.Perdido
                    ? "Motivo de prueba"
                    : null,
                MultaUsd = estado == EstadoPrestamo.Perdido ? 45m : null,
                TasaUsada = estado == EstadoPrestamo.Perdido ? 63.5m : null,
                MultaDop = estado == EstadoPrestamo.Perdido ? 2857.50m : null,
                MultaCalculadaEn = estado == EstadoPrestamo.Perdido ? ahora : null
            });
        }

        await db.SaveChangesAsync();
        return new Datos(socioId, ejemplarId, recursoId, prestamoId);
    }

    private sealed record Datos(
        Guid SocioId,
        Guid EjemplarId,
        Guid RecursoId,
        Guid? PrestamoId);

    /// <summary>Fábrica que crea un contexto nuevo por llamada, como hace el host.</summary>
    private sealed class FabricaDePrueba(DbContextOptions<BibliotecaDbContext> opciones)
        : IDbContextFactory<BibliotecaDbContext>
    {
        public BibliotecaDbContext CreateDbContext() => new(opciones);

        public Task<BibliotecaDbContext> CreateDbContextAsync(CancellationToken cancelacion = default) =>
            Task.FromResult(CreateDbContext());
    }

    private sealed class PermisosFalso : IServicioDePermisos
    {
        public Task<HashSet<string>> OperacionesDeAsync(
            Guid usuarioId,
            CancellationToken cancelacion = default) =>
            Task.FromResult(new HashSet<string>(StringComparer.Ordinal) { "prestamos.especial" });

        public Task OtorgarAsync(
            Guid usuarioId,
            string operacion,
            Guid solicitudId,
            DateTimeOffset momento,
            CancellationToken cancelacion = default) =>
            Task.CompletedTask;
    }

    /// <summary>Proveedor de tasa de cambio de prueba: siempre entrega la misma tasa (RD-12, sin red).</summary>
    private sealed class TasaFija(decimal valor) : IProveedorDeTasaDeCambio
    {
        public Task<TasaDeCambio?> ObtenerAsync(
            string monedaBase,
            string monedaDestino,
            CancellationToken cancelacion = default) =>
            Task.FromResult<TasaDeCambio?>(new TasaDeCambio(valor, DateTimeOffset.UtcNow));
    }
}
