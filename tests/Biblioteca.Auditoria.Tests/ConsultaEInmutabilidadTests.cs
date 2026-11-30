using System.Reflection;
using Biblioteca.Api.Controllers;
using Biblioteca.Auditoria;
using Biblioteca.Auditoria.Persistencia;
using Biblioteca.Nucleo.Auditoria;
using Biblioteca.Nucleo.Errores;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca.Auditoria.Tests;

/// <summary>
/// RF-AUD-06 y RF-AUD-07: el historial es de sólo lectura para el Administrador y
/// admite filtros por usuario, entidad y rango de fechas.
/// </summary>
public sealed class ConsultaEInmutabilidadTests
{
    [Fact]
    public async Task ConsultarComoEstandar_RechazaAcceso()
    {
        // Arrange
        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());

        // Act
        var accion = async () => await auditoria.ConsultarAsync(
            esAdministrador: false, null, null, null, null);

        // Assert
        var error = await Assert.ThrowsAsync<ExcepcionDominio>(accion);
        Assert.Equal(TipoError.NoAutorizado, error.Tipo);
        Assert.Equal("auditoria.accesoDenegado", error.Codigo);
    }

    [Fact]
    public async Task ConsultarComoAdministrador_FiltraPorUsuarioEntidadYRango()
    {
        // Arrange
        var usuarioUno = Guid.NewGuid();
        var usuarioDos = Guid.NewGuid();
        var entidadUno = Guid.NewGuid();
        var entidadDos = Guid.NewGuid();
        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());

        await PublicarAsync(auditoria, usuarioUno, "usuario.rol.cambiado", "Usuario", entidadUno,
            DateTimeOffset.Parse("2026-11-27T10:00:00Z"));
        await PublicarAsync(auditoria, usuarioUno, "documento.subida", "Documento", entidadDos,
            DateTimeOffset.Parse("2026-11-29T10:00:00Z"));
        await PublicarAsync(auditoria, usuarioDos, "documento.eliminacion", "Documento", entidadDos,
            DateTimeOffset.Parse("2026-12-01T10:00:00Z"));

        // Act
        var porUsuario = await auditoria.ConsultarAsync(true, usuarioUno, null, null, null);
        var porEntidad = await auditoria.ConsultarAsync(true, null, "Documento", null, null);
        var porRango = await auditoria.ConsultarAsync(
            true, null, null, new DateOnly(2026, 11, 29), new DateOnly(2026, 11, 30));

        // Assert
        Assert.Equal(2, porUsuario.Count);
        Assert.All(porUsuario, r => Assert.Equal(usuarioUno.ToString(), r.UsuarioQueActuo));

        Assert.Equal(2, porEntidad.Count);
        Assert.All(porEntidad, r => Assert.Equal("Documento", r.EntidadAfectada));

        var unico = Assert.Single(porRango);
        Assert.Equal("documento.subida", unico.Accion);
        Assert.Equal(entidadDos.ToString(), unico.EntidadId);
    }

    [Fact]
    public async Task ConsultarConFiltrosInvalidos_RechazaLosValores()
    {
        // Arrange
        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());

        // Act
        var rango = async () => await auditoria.ConsultarAsync(
            true, null, null, new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 29));
        var entidad = async () => await auditoria.ConsultarAsync(
            true, null, "TablaInventada", null, null);

        // Assert
        Assert.Equal("auditoria.rangoInvalido", (await Assert.ThrowsAsync<ExcepcionDominio>(rango)).Codigo);
        Assert.Equal("auditoria.entidadInvalida", (await Assert.ThrowsAsync<ExcepcionDominio>(entidad)).Codigo);
    }

    [Fact]
    public async Task ModificarRegistro_RechazaCambio()
    {
        // Arrange
        var opciones = InfraestructuraDePruebas.Opciones<AuditoriaDbContext>();
        var auditoria = new ServicioDeAuditoria(new Fabrica<AuditoriaDbContext>(opciones));

        await PublicarAsync(
            auditoria, Guid.NewGuid(), "documento.subida", "Documento", Guid.NewGuid(),
            DateTimeOffset.Parse("2026-11-29T10:00:00Z"));

        await using var db = new AuditoriaDbContext(opciones);
        var registro = await db.Registros.SingleAsync();
        registro.Accion = "documento.eliminacion";

        // Act
        var accion = async () => { await db.SaveChangesAsync(); };

        // Assert
        var error = await Assert.ThrowsAsync<ExcepcionDominio>(accion);
        Assert.Equal("auditoria.inmutable", error.Codigo);
    }

    [Fact]
    public async Task BorrarRegistro_RechazaEliminacion()
    {
        // Arrange
        var opciones = InfraestructuraDePruebas.Opciones<AuditoriaDbContext>();
        var auditoria = new ServicioDeAuditoria(new Fabrica<AuditoriaDbContext>(opciones));

        await PublicarAsync(
            auditoria, Guid.NewGuid(), "documento.subida", "Documento", Guid.NewGuid(),
            DateTimeOffset.Parse("2026-11-29T10:00:00Z"));

        await using var db = new AuditoriaDbContext(opciones);
        db.Registros.Remove(db.Registros.Single());

        // Act
        var accion = async () => { await db.SaveChangesAsync(); };

        // Assert
        var error = await Assert.ThrowsAsync<ExcepcionDominio>(accion);
        Assert.Equal("auditoria.inmutable", error.Codigo);
    }

    [Fact]
    public void ControladorDeAuditoria_SoloExponeConsulta()
    {
        // Arrange
        var metodos = typeof(AuditoriasController).GetMethods(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        // Act
        var consulta = Assert.Single(metodos);

        // Assert
        Assert.Equal("Consultar", consulta.Name);
        Assert.NotNull(consulta.GetCustomAttribute<HttpGetAttribute>());
        Assert.Null(consulta.GetCustomAttribute<HttpPostAttribute>());
        Assert.Null(consulta.GetCustomAttribute<HttpPutAttribute>());
        Assert.Null(consulta.GetCustomAttribute<HttpDeleteAttribute>());
        Assert.Null(consulta.GetCustomAttribute<HttpPatchAttribute>());
    }

    private static async Task PublicarAsync(
        ServicioDeAuditoria auditoria,
        Guid usuario,
        string accion,
        string entidad,
        Guid entidadId,
        DateTimeOffset fecha)
        => await auditoria.PublicarAsync(new EntradaAuditoria(
            usuario.ToString(),
            accion,
            entidad,
            entidadId.ToString(),
            fecha,
            ValoresDeAuditoria.Par("Estado", "Anterior"),
            ValoresDeAuditoria.Par("Estado", "Nuevo")));

    private static Fabrica<AuditoriaDbContext> NuevaFabricaDeAuditoria()
        => new(InfraestructuraDePruebas.Opciones<AuditoriaDbContext>());
}
