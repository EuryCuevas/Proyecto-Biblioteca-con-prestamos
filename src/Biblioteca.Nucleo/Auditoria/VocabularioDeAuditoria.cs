namespace Biblioteca.Nucleo.Auditoria;

/// <summary>Nombres estables de entidades y acciones auditadas.</summary>
public static class VocabularioDeAuditoria
{
    public const string SolicitudPermiso = "SolicitudPermiso";
    public const string Documento = "Documento";
    public const string Usuario = "Usuario";
    public const string CodigoRecuperacion = "CodigoRecuperacion";

    public const string SolicitudAprobada = "solicitud.aprobada";
    public const string SolicitudRechazada = "solicitud.rechazada";
    public const string DocumentoSubido = "documento.subida";
    public const string DocumentoEliminado = "documento.eliminacion";
    public const string RolCambiado = "usuario.rol.cambiado";
    public const string UsuarioDesactivado = "usuario.desactivado";
    public const string UsuarioReactivado = "usuario.reactivado";
    public const string ContrasenaRestablecida = "contrasena.restablecida";
    public const string ContrasenaRestablecidaPorAdmin = "contrasena.restablecidaPorAdministrador";

    public static readonly string[] Entidades =
    [
        SolicitudPermiso,
        Documento,
        Usuario,
        CodigoRecuperacion
    ];
}
