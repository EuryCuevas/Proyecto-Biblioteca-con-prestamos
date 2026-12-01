namespace Biblioteca.Identidad;

/// <summary>
/// Claves de las operaciones del sistema. Se usan como identificador estable en
/// <see cref="PoliticaDeOperaciones"/> y en <see cref="Autorizacion.RequiereOperacionAttribute"/>,
/// de modo que la declaración de una operación y su exigencia de rol no puedan
/// desincronizarse.
/// </summary>
public static class Operaciones
{
    // --- Sesión (RF-CA-03, RF-CA-07, RF-CA-18) ---
    public const string Autenticarse = "sesion.autenticar";
    public const string ConsultarYO = "sesion.consultarYO";
    public const string CerrarSesion = "sesion.cerrar";

    // --- Contraseña del propio usuario (RF-CA-22) ---
    public const string CambiarPasswordPropia = "password.cambiarPropia";

    // --- Administración de usuarios (RF-CA-08, RF-CA-20, RF-CA-21) ---
    public const string UsuariosListar = "usuarios.listar";
    public const string UsuariosCambiarRol = "usuarios.cambiarRol";
    public const string UsuariosDesactivar = "usuarios.desactivar";
    public const string UsuariosReactivar = "usuarios.reactivar";
    public const string UsuariosForzarRestablecimiento = "usuarios.forzarRestablecimiento";

    // --- Gestión de permisos (pieza 2, semanas 6-8) ---
    public const string SolicitudesCrear = "solicitudes.crear";
    public const string SolicitudesListarPendientes = "solicitudes.listarPendientes";
    public const string SolicitudesListarMias = "solicitudes.listarMias";
    public const string SolicitudesAprobar = "solicitudes.aprobar";
    public const string SolicitudesRechazar = "solicitudes.rechazar";

    // --- Documentos (pieza 3, semana 9) ---
    public const string DocumentosSubir = "documentos.subir";
    public const string DocumentosListar = "documentos.listar";
    public const string DocumentosDescargar = "documentos.descargar";
    public const string DocumentosEliminar = "documentos.eliminar";

    // --- Préstamos / Negocio (pieza 3) ---
    public const string PrestamosSolicitar = "prestamos.solicitar";
    public const string PrestamosAprobar = "prestamos.aprobar";
    public const string PrestamosRechazar = "prestamos.rechazar";
    public const string PrestamosDevolver = "prestamos.devolver";
    public const string PrestamosDeclararPerdido = "prestamos.declararPerdido";
    public const string PrestamosSolicitarEspecial = "prestamos.solicitarEspecial";
    public const string PrestamosListar = "prestamos.listar";
    public const string PrestamosListarMios = "prestamos.listarMios";

    // --- Lecturas del catálogo y del socio (frontend) ---
    public const string CatalogoConsultar = "catalogo.consultar";
    public const string SociosConsultarMio = "socios.consultarMio";
    public const string SociosListar = "socios.listar";

    // --- Notificaciones (pieza 4, práctica 5) ---
    public const string NotificacionesConsultar = "notificaciones.consultar";
    public const string NotificacionesMarcarLeida = "notificaciones.marcarLeida";
    public const string NotificacionesConfigurarCorreo = "notificaciones.configurarCorreo";

    // --- Reportes (pieza 5, práctica 5; RF-REP-01..05) ---
    public const string ReportesSolicitudesPorEstado = "reportes.solicitudesPorEstado";
    public const string ReportesPuntualidadPorEditorial = "reportes.puntualidadPorEditorial";

    // --- Auditoría (pieza 6, semana 14) ---
    public const string AuditoriaConsultar = "auditoria.consultar";

    // --- Correo (soporte de revisión en contenedor) ---
    public const string CorreoConsultarCola = "correo.consultarCola";
}
