using Biblioteca.Auditoria;
using Biblioteca.Auditoria.Persistencia;
using Biblioteca.Identidad;
using Biblioteca.Identidad.Administracion;
using Biblioteca.Identidad.Contrasenas;
using Biblioteca.Identidad.Entidades;
using Biblioteca.Identidad.Password;
using Biblioteca.Identidad.Persistencia;
using Biblioteca.Nucleo.Auditoria;
using Biblioteca.Nucleo.Configuracion;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Biblioteca.Auditoria.Tests;

/// <summary>
/// RF-AUD-04 y RF-AUD-05: rol, estado y restablecimiento de contraseña se registran;
/// la contraseña y el código nunca entran en el historial.
/// </summary>
public sealed class AuditoriaDeIdentidadTests
{
    private static readonly DateTimeOffset Instante =
        DateTimeOffset.Parse("2026-11-29T11:30:00Z");

    private static readonly OpcionesCorreo Correo = new()
    {
        UrlBasePublica = "http://localhost:8080",
        MinutosValidezToken = 30
    };

    [Fact]
    public async Task CambiarRol_DejaRegistroConRolAnteriorYNuevo()
    {
        // Arrange
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var adminId = Guid.NewGuid();
        var usuario = AsercionesDeAuditoria.NuevoUsuario("estandar@biblioteca.local");
        var fabrica = new Fabrica<IdentidadDbContext>(
            InfraestructuraDePruebas.Opciones<IdentidadDbContext>());

        await using (var db = fabrica.CreateDbContext())
        {
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeAdministracion(
            fabrica, new SesionesFalsas(), auditoria, reloj);

        // Act
        await servicio.CambiarRolAsync(usuario.Id, Rol.Administrador, actorId: adminId);

        // Assert
        var registro = Assert.Single(await auditoria.ConsultarAsync(true, null, null, null, null));
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(adminId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.RolCambiado, registro.Accion);
        Assert.Equal(VocabularioDeAuditoria.Usuario, registro.EntidadAfectada);
        Assert.Equal(usuario.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains("\"Rol\":\"Estandar\"", registro.ValorAnterior);
        Assert.Contains("\"Rol\":\"Administrador\"", registro.ValorNuevo);
    }

    [Fact]
    public async Task DesactivarUsuario_DejaRegistroConActorYSesionesCerradas()
    {
        // Arrange
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var adminId = Guid.NewGuid();
        var usuario = AsercionesDeAuditoria.NuevoUsuario("socio@biblioteca.local");
        var fabrica = new Fabrica<IdentidadDbContext>(
            InfraestructuraDePruebas.Opciones<IdentidadDbContext>());

        await using (var db = fabrica.CreateDbContext())
        {
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeAdministracion(
            fabrica, new SesionesFalsas(), auditoria, reloj);

        // Act
        await servicio.DesactivarAsync(usuario.Id, adminId);

        // Assert
        var registro = Assert.Single(await auditoria.ConsultarAsync(true, null, null, null, null));
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(adminId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.UsuarioDesactivado, registro.Accion);
        Assert.Equal(usuario.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains("\"Activo\":true", registro.ValorAnterior);
        Assert.Contains("\"Activo\":false", registro.ValorNuevo);
        Assert.Contains("\"SesionesCerradas\":1", registro.ValorNuevo);
    }

    [Fact]
    public async Task ReactivarUsuario_DejaRegistroConValorAnteriorYNuevo()
    {
        // Arrange
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var adminId = Guid.NewGuid();
        var usuario = AsercionesDeAuditoria.NuevoUsuario(
            "inactivo@biblioteca.local", activo: false);
        var fabrica = new Fabrica<IdentidadDbContext>(
            InfraestructuraDePruebas.Opciones<IdentidadDbContext>());

        await using (var db = fabrica.CreateDbContext())
        {
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeAdministracion(
            fabrica, new SesionesFalsas(), auditoria, reloj);

        // Act
        await servicio.ReactivarAsync(usuario.Id, actorId: adminId);

        // Assert
        var registro = Assert.Single(await auditoria.ConsultarAsync(true, null, null, null, null));
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(adminId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.UsuarioReactivado, registro.Accion);
        Assert.Equal(usuario.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains("\"Activo\":false", registro.ValorAnterior);
        Assert.Contains("\"Activo\":true", registro.ValorNuevo);
        Assert.Contains(adminId.ToString(), registro.ValorNuevo);
    }

    [Fact]
    public async Task RestablecerConCodigo_DejaRegistroPropioSinCodigoNiContrasena()
    {
        // Arrange
        const string codigo = "codigo-de-recuperacion-de-prueba-123456789";
        const string nuevaContrasena = "NuevaClave2026";
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var usuario = AsercionesDeAuditoria.NuevoUsuario("propietario@biblioteca.local");
        var hasher = new PasswordHasher<Usuario>();
        var hashInicial = hasher.HashPassword(usuario, "ClaveInicial2026");
        usuario.PasswordHash = hashInicial;

        var fabrica = new Fabrica<IdentidadDbContext>(
            InfraestructuraDePruebas.Opciones<IdentidadDbContext>());

        await using (var db = fabrica.CreateDbContext())
        {
            db.Usuarios.Add(usuario);
            db.CodigosRecuperacion.Add(new CodigoRecuperacion
            {
                UsuarioId = usuario.Id,
                Usuario = usuario,
                CodigoHash = GeneradorDeSecretos.Hash(codigo),
                EmitidoEn = Instante.AddMinutes(-2),
                VenceEn = Instante.AddMinutes(30)
            });
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var servicio = new ServicioDeContrasenas(
            fabrica,
            hasher,
            new SesionesFalsas(),
            new EncoladorFalso(),
            reloj,
            Options.Create(Correo),
            auditoria);

        // Act
        await servicio.RestablecerConCodigoAsync(codigo, nuevaContrasena);

        // Assert
        var registros = await auditoria.ConsultarAsync(true, null, null, null, null);
        var registro = Assert.Single(registros);
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(usuario.Id.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.ContrasenaRestablecida, registro.Accion);
        Assert.Equal(VocabularioDeAuditoria.Usuario, registro.EntidadAfectada);
        Assert.Equal(usuario.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains("\"IniciadoPor\":\"propietario\"", registro.ValorNuevo);

        string hashNuevo;
        await using (var db = fabrica.CreateDbContext())
        {
            hashNuevo = (await db.Usuarios.FindAsync(usuario.Id))!.PasswordHash;
        }

        AsercionesDeAuditoria.ComprobarSinSecretos(
            registros, codigo, nuevaContrasena, hashInicial, hashNuevo);
    }

    [Fact]
    public async Task ForzarRestablecimiento_DejaRegistroDelAdminSinCodigoNiContrasena()
    {
        // Arrange
        const string nuevaContrasenaElegidaPorNadie = "NoSeUsaEstaClave2026";
        var reloj = InfraestructuraDePruebas.RelojFijo(Instante);
        var adminId = Guid.NewGuid();
        var usuario = AsercionesDeAuditoria.NuevoUsuario("forzado@biblioteca.local");
        var fabrica = new Fabrica<IdentidadDbContext>(
            InfraestructuraDePruebas.Opciones<IdentidadDbContext>());

        await using (var db = fabrica.CreateDbContext())
        {
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
        }

        var auditoria = new ServicioDeAuditoria(NuevaFabricaDeAuditoria());
        var encolador = new EncoladorFalso();
        var servicio = new ServicioDeContrasenas(
            fabrica,
            new PasswordHasher<Usuario>(),
            new SesionesFalsas(),
            encolador,
            reloj,
            Options.Create(Correo),
            auditoria);

        // Act
        await servicio.ForzarRestablecimientoAsync(
            usuario.Id, "http://localhost:8080", actorId: adminId);

        // Assert
        var registros = await auditoria.ConsultarAsync(true, null, null, null, null);
        var registro = Assert.Single(registros);
        AsercionesDeAuditoria.ComprobarRegistroCompleto(registro);
        Assert.Equal(adminId.ToString(), registro.UsuarioQueActuo);
        Assert.Equal(VocabularioDeAuditoria.ContrasenaRestablecidaPorAdmin, registro.Accion);
        Assert.Equal(VocabularioDeAuditoria.Usuario, registro.EntidadAfectada);
        Assert.Equal(usuario.Id.ToString(), registro.EntidadId);
        Assert.Equal(Instante, registro.FechaHora);
        Assert.Contains(adminId.ToString(), registro.ValorNuevo);
        Assert.Contains("\"CodigoEnviado\":true", registro.ValorNuevo);

        var codigo = AsercionesDeAuditoria.CodigoDelCorreo(
            Assert.Single(encolador.Cuerpos));

        string hashNuevo;
        await using (var db = fabrica.CreateDbContext())
        {
            hashNuevo = (await db.Usuarios.FindAsync(usuario.Id))!.PasswordHash;
        }

        AsercionesDeAuditoria.ComprobarSinSecretos(
            registros,
            codigo ?? string.Empty,
            nuevaContrasenaElegidaPorNadie,
            "hash-inicial-de-prueba",
            hashNuevo);
    }

    private static Fabrica<AuditoriaDbContext> NuevaFabricaDeAuditoria()
        => new(InfraestructuraDePruebas.Opciones<AuditoriaDbContext>());
}
