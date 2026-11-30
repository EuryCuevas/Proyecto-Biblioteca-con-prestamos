using Biblioteca.Auditoria;
using Biblioteca.Auditoria.Persistencia;
using Biblioteca.Documentos;
using Biblioteca.Documentos.Entidades;
using Biblioteca.Documentos.Persistencia;
using Biblioteca.Nucleo.Auditoria;
using Biblioteca.Permisos.Persistencia;
using Biblioteca.Permisos.Solicitudes;

namespace Biblioteca.Auditoria.Tests;

/// <summary>
/// RF-AUD-02 y RF-AUD-03: toda resolución de permiso y toda acción sobre documentos
/// deja una entrada completa en el historial.
/// </summary>
public sealed class AuditoriaDePiezasTests
{
    private static readonly DateTimeOffset Instante =
        DateTimeOffset.Parse("2026-11-29T10:15:00Z");

    [Fact]
    public async Task AprobarSolicitud_DejaRegistroConAdminEstadoYFecha()
    {
        // Arrange
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var adminId = Guid.NewGuid();
        var socioId = Guid.NewGuid();
        var fabricaPermisos = new Fabrica<PermisosDbContext>(
            InfraestructuraDePruebas.Opciones<PermisosDbContext>());
        var solicitud = new SolicitudPermiso
        {
            SolicitanteId = socioId,
            Operacion = "PrestamosSolicitar",
            Estado = EstadoSolicitud.Pendiente,
            CreadaEn = Instante.AddMinutes(-10)
        };

        await using (var db = fabricaPermisos.CreateDbContext())
        {
            db.SolicitudesPermiso.Add(solicitud);
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeSolicitudes(
            fabricaPermisos,
            new ServicioDePermisos(fabricaPermisos),
            reloj,
            auditoria: auditoria);

        // Act
        await servicio.AprobarAsync(solicitud.Id, adminId);

        // Assert
        var registros = await auditoria.ConsultarAsync(true, null, null, null, null);
        var registro = Assert.Single(registros);
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(adminId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.SolicitudAprobada, registro.Accion);
        Assert.Equal(VocabularioDeAuditoria.SolicitudPermiso, registro.EntidadAfectada);
        Assert.Equal(solicitud.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains("\"Estado\":\"Pendiente\"", registro.ValorAnterior);
        Assert.Contains("\"Estado\":\"Aprobada\"", registro.ValorNuevo);
        Assert.Contains(adminId.ToString(), registro.ValorNuevo);
    }

    [Fact]
    public async Task RechazarSolicitud_DejaRegistroConMotivo()
    {
        // Arrange
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var adminId = Guid.NewGuid();
        var socioId = Guid.NewGuid();
        var fabricaPermisos = new Fabrica<PermisosDbContext>(
            InfraestructuraDePruebas.Opciones<PermisosDbContext>());
        var solicitud = new SolicitudPermiso
        {
            SolicitanteId = socioId,
            Operacion = "PrestamosSolicitar",
            Estado = EstadoSolicitud.Pendiente,
            CreadaEn = Instante.AddMinutes(-10)
        };

        await using (var db = fabricaPermisos.CreateDbContext())
        {
            db.SolicitudesPermiso.Add(solicitud);
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeSolicitudes(
            fabricaPermisos,
            new ServicioDePermisos(fabricaPermisos),
            reloj,
            auditoria: auditoria);

        // Act
        await servicio.RechazarAsync(solicitud.Id, adminId, "Faltan datos del socio");

        // Assert
        var registro = Assert.Single(await auditoria.ConsultarAsync(true, null, null, null, null));
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(adminId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.SolicitudRechazada, registro.Accion);
        Assert.Equal(solicitud.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains("\"Estado\":\"Rechazada\"", registro.ValorNuevo);
        Assert.Contains("Faltan datos del socio", registro.ValorNuevo);
    }

    [Fact]
    public async Task SubirDocumento_DejaRegistroConNombreTipoYTamano()
    {
        // Arrange
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var usuarioId = Guid.NewGuid();
        var fabricaDocumentos = new Fabrica<DocumentosDbContext>(
            InfraestructuraDePruebas.Opciones<DocumentosDbContext>());
        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeDocumentos(
            fabricaDocumentos,
            new AlmacenFalso(),
            new OpcionesDeDocumentos(),
            reloj,
            auditoria);
        var contenido = new MemoryStream("contenido de prueba"u8.ToArray());

        // Act
        var documento = await servicio.SubirAsync(
            usuarioId, "acta.pdf", "application/pdf", contenido);

        // Assert
        var registro = Assert.Single(await auditoria.ConsultarAsync(true, null, null, null, null));
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(usuarioId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.DocumentoSubido, registro.Accion);
        Assert.Equal(VocabularioDeAuditoria.Documento, registro.EntidadAfectada);
        Assert.Equal(documento.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Equal("null", registro.ValorAnterior);
        Assert.Contains("\"Nombre\":\"acta.pdf\"", registro.ValorNuevo);
        Assert.Contains("\"Tipo\":\"application/pdf\"", registro.ValorNuevo);
        Assert.Contains("\"TamanoEnBytes\":19", registro.ValorNuevo);
    }

    [Fact]
    public async Task EliminarDocumento_DejaRegistroConValorAnteriorYNuevo()
    {
        // Arrange
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var usuarioId = Guid.NewGuid();
        var fabricaDocumentos = new Fabrica<DocumentosDbContext>(
            InfraestructuraDePruebas.Opciones<DocumentosDbContext>());
        var documento = new Documento
        {
            Id = Guid.NewGuid(),
            Nombre = "acta.pdf",
            Tipo = "application/pdf",
            TamanoEnBytes = 19,
            SubidoPorId = usuarioId,
            SubidoEn = Instante.AddDays(-1)
        };

        await using (var db = fabricaDocumentos.CreateDbContext())
        {
            db.Documentos.Add(documento);
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeDocumentos(
            fabricaDocumentos,
            new AlmacenFalso(),
            new OpcionesDeDocumentos(),
            reloj,
            auditoria);

        // Act
        await servicio.EliminarAsync(documento.Id, usuarioId, esAdministrador: false);

        // Assert
        var registro = Assert.Single(await auditoria.ConsultarAsync(true, null, null, null, null));
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(usuarioId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.DocumentoEliminado, registro.Accion);
        Assert.Equal(documento.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains("\"EliminadoEn\":\"null\"", registro.ValorAnterior);
        Assert.Contains("\"EliminadoEn\":", registro.ValorNuevo);
        Assert.Contains("2026-11-29", registro.ValorNuevo, StringComparison.Ordinal);
    }

    private static Fabrica<AuditoriaDbContext> NuevaFabricaDeAuditoria()
        => new(InfraestructuraDePruebas.Opciones<AuditoriaDbContext>());

    private sealed class AlmacenFalso : IAlmacenDeArchivos
    {
        private readonly Dictionary<Guid, byte[]> archivos = [];

        public Task GuardarAsync(
            Guid documentoId,
            Stream contenido,
            CancellationToken cancelacion = default)
        {
            using var memoria = new MemoryStream();
            contenido.CopyTo(memoria);
            archivos[documentoId] = memoria.ToArray();
            return Task.CompletedTask;
        }

        public Task<Stream?> AbrirAsync(Guid documentoId, CancellationToken cancelacion = default)
            => Task.FromResult<Stream?>(
                archivos.TryGetValue(documentoId, out var bytes)
                    ? new MemoryStream(bytes, writable: false)
                    : null);
    }
}
