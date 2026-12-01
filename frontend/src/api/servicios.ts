import { construirConsulta, peticion } from './cliente'
import type {
  CambioDeEstado,
  CambioDeRol,
  CorreoEnCola,
  Documento,
  EjemplarDeCatalogo,
  EstadoPrestamo,
  FilaPuntualidadPorEditorial,
  FilaSolicitudesPorEstado,
  FiltrosDeAuditoria,
  Notificacion,
  Prestamo,
  PrestamoDeAccion,
  RecursoDeCatalogo,
  RegistroDeAuditoria,
  RespuestaInicioSesion,
  Socio,
  SolicitudDePermiso,
  UsuarioAdministrado,
  UsuarioSesion,
} from './tipos'

// =============================================================================================
// Sesión y cuentas
// =============================================================================================

export const iniciarSesion = (correo: string, contrasena: string) =>
  peticion<RespuestaInicioSesion>('/sesion/iniciar', {
    method: 'POST',
    cuerpo: { correo, contrasena },
  })

export const consultarYo = () => peticion<UsuarioSesion>('/sesion/yo')

export const cerrarSesion = () => peticion<void>('/sesion/cerrar', { method: 'POST' })

export const registrarCuenta = (nombre: string, correo: string, contrasena: string) =>
  peticion<{ mensaje: string }>('/usuarios/registro', {
    method: 'POST',
    cuerpo: { nombre, correo, contrasena },
  })

export const reenviarActivacion = (correo: string) =>
  peticion<{ mensaje: string }>('/usuarios/reenviar-activacion', {
    method: 'POST',
    cuerpo: { correo },
  })

export const activarCuenta = (token: string) =>
  peticion<{ mensaje: string }>(`/usuarios/activar${construirConsulta({ token })}`)

export const solicitarRecuperacion = (correo: string) =>
  peticion<{ mensaje: string }>('/contrasenas/recuperacion', {
    method: 'POST',
    cuerpo: { correo },
  })

export const comprobarCodigoDeRecuperacion = (codigo: string) =>
  peticion<{ mensaje: string }>(
    `/contrasenas/recuperacion${construirConsulta({ codigo })}`,
  )

export const restablecerContrasena = (codigo: string, contrasenaNueva: string) =>
  peticion<{ mensaje: string }>('/contrasenas/restablecer', {
    method: 'POST',
    cuerpo: { codigo, contrasenaNueva },
  })

export const cambiarContrasenaPropia = (
  contrasenaActual: string,
  contrasenaNueva: string,
) =>
  peticion<{ mensaje: string }>('/contrasenas/propia', {
    method: 'POST',
    cuerpo: { contrasenaActual, contrasenaNueva },
  })

// =============================================================================================
// Catálogo y socios
// =============================================================================================

export const listarRecursos = (texto: string, soloDisponibles: boolean) =>
  peticion<RecursoDeCatalogo[]>(
    `/catalogo/recursos${construirConsulta({
      texto,
      soloDisponibles: soloDisponibles ? 'true' : undefined,
    })}`,
  )

export const listarEjemplares = (recursoId: string) =>
  peticion<EjemplarDeCatalogo[]>(`/catalogo/recursos/${recursoId}/ejemplares`)

export const consultarMiSocio = () => peticion<Socio>('/socios/mio')

export const listarSocios = () => peticion<Socio[]>('/socios')

// =============================================================================================
// Préstamos
// =============================================================================================

export const listarMisPrestamos = (estado?: EstadoPrestamo) =>
  peticion<Prestamo[]>(`/prestamos/mios${construirConsulta({ estado })}`)

export const listarPrestamos = (estado?: EstadoPrestamo) =>
  peticion<Prestamo[]>(`/prestamos${construirConsulta({ estado })}`)

export const solicitarPrestamo = (ejemplarId: string) =>
  peticion<PrestamoDeAccion>('/prestamos/solicitar', {
    method: 'POST',
    cuerpo: { ejemplarId },
  })

export const solicitarPrestamoEspecial = (ejemplarId: string) =>
  peticion<PrestamoDeAccion>('/prestamos/solicitar-especial', {
    method: 'POST',
    cuerpo: { ejemplarId },
  })

export const aprobarPrestamo = (id: string) =>
  peticion<PrestamoDeAccion>('/prestamos/aprobar', {
    method: 'POST',
    cuerpo: { id },
  })

export const rechazarPrestamo = (id: string, motivo: string) =>
  peticion<PrestamoDeAccion>('/prestamos/rechazar', {
    method: 'POST',
    cuerpo: { id, motivo },
  })

export const devolverPrestamo = (id: string) =>
  peticion<PrestamoDeAccion>('/prestamos/devolver', {
    method: 'POST',
    cuerpo: { id },
  })

export const declararPrestamoPerdido = (id: string, motivo: string) =>
  peticion<PrestamoDeAccion>('/prestamos/declarar-perdido', {
    method: 'POST',
    cuerpo: { id, motivo },
  })

// =============================================================================================
// Solicitudes de permiso
// =============================================================================================

export const crearSolicitud = (operacion: string) =>
  peticion<{
    id: string
    estado: string
    solicitanteId: string
    operacion: string
    creadaEn: string
  }>('/solicitudes', {
    method: 'POST',
    cuerpo: { operacion },
  })

export const listarSolicitudesMias = () =>
  peticion<SolicitudDePermiso[]>('/solicitudes/mias')

export const listarSolicitudesPendientes = () =>
  peticion<SolicitudDePermiso[]>('/solicitudes/pendientes')

export const aprobarSolicitud = (solicitudId: string) =>
  peticion<Record<string, unknown>>('/solicitudes/aprobar', {
    method: 'POST',
    cuerpo: { solicitudId },
  })

export const rechazarSolicitud = (solicitudId: string, motivo: string) =>
  peticion<Record<string, unknown>>('/solicitudes/rechazar', {
    method: 'POST',
    cuerpo: { solicitudId, motivo },
  })

// =============================================================================================
// Notificaciones
// =============================================================================================

export const listarNotificaciones = () =>
  peticion<Notificacion[]>('/notificaciones')

export const marcarNotificacionLeida = (id: string) =>
  peticion<void>(`/notificaciones/${id}/leer`, { method: 'POST' })

export const activarCorreoDeNotificaciones = () =>
  peticion<void>('/notificaciones/correo/activar', { method: 'POST' })

export const desactivarCorreoDeNotificaciones = () =>
  peticion<void>('/notificaciones/correo/desactivar', { method: 'POST' })

// =============================================================================================
// Documentos
// =============================================================================================

export const listarDocumentos = () => peticion<Documento[]>('/documentos')

export const subirDocumento = (archivo: File) => {
  const formulario = new FormData()
  formulario.append('archivo', archivo)
  return peticion<Documento>('/documentos', { method: 'POST', formulario })
}

export const eliminarDocumento = (id: string) =>
  peticion<Documento>('/documentos/eliminar', {
    method: 'POST',
    cuerpo: { id },
  })

export const rutaDeDescargaDeDocumento = (id: string) =>
  `/documentos/descargar${construirConsulta({ id })}`

// =============================================================================================
// Reportes
// =============================================================================================

export const solicitudesPorEstado = (desde: string, hasta: string) =>
  peticion<FilaSolicitudesPorEstado[]>(
    `/reportes/solicitudes-por-estado${construirConsulta({ desde, hasta })}`,
  )

export const puntualidadPorEditorial = (desde: string, hasta: string) =>
  peticion<FilaPuntualidadPorEditorial[]>(
    `/reportes/puntualidad-por-editorial${construirConsulta({ desde, hasta })}`,
  )

// =============================================================================================
// Auditoría, administración y cola de correo
// =============================================================================================

export const consultarAuditoria = (filtros: FiltrosDeAuditoria) =>
  peticion<RegistroDeAuditoria[]>(
    `/auditoria${construirConsulta({
      usuarioId: filtros.usuarioId,
      entidad: filtros.entidad,
      desde: filtros.desde,
      hasta: filtros.hasta,
    })}`,
  )

export const listarUsuarios = () => peticion<UsuarioAdministrado[]>('/usuarios')

export const cambiarRol = (usuarioId: string, rol: string) =>
  peticion<CambioDeRol>('/usuarios/cambiar-rol', {
    method: 'POST',
    cuerpo: { usuarioId, rol },
  })

export const desactivarUsuario = (usuarioId: string) =>
  peticion<CambioDeEstado>('/usuarios/desactivar', {
    method: 'POST',
    cuerpo: { usuarioId },
  })

export const reactivarUsuario = (usuarioId: string) =>
  peticion<CambioDeEstado>('/usuarios/reactivar', {
    method: 'POST',
    cuerpo: { usuarioId },
  })

export const restablecerContrasenaDeUsuario = (usuarioId: string) =>
  peticion<{ mensaje: string }>('/usuarios/restablecer-contrasena', {
    method: 'POST',
    cuerpo: { usuarioId },
  })

export const consultarColaDeCorreo = (cantidad = 20) =>
  peticion<CorreoEnCola[]>(`/correo/cola${construirConsulta({ cantidad })}`)

// =============================================================================================
// Claves de caché de React Query
// =============================================================================================

export const claves = {
  yo: ['sesion', 'yo'] as const,
  miSocio: ['socios', 'mio'] as const,
  socios: ['socios', 'todos'] as const,
  recursos: (texto: string, soloDisponibles: boolean) =>
    ['catalogo', 'recursos', texto, soloDisponibles] as const,
  ejemplares: (recursoId: string) => ['catalogo', 'ejemplares', recursoId] as const,
  misPrestamos: (estado?: EstadoPrestamo) =>
    ['prestamos', 'mios', estado ?? 'todos'] as const,
  prestamos: (estado?: EstadoPrestamo) =>
    ['prestamos', 'todos', estado ?? 'todos'] as const,
  solicitudesMias: ['solicitudes', 'mias'] as const,
  solicitudesPendientes: ['solicitudes', 'pendientes'] as const,
  notificaciones: ['notificaciones'] as const,
  documentos: ['documentos'] as const,
  reporteSolicitudes: (desde: string, hasta: string) =>
    ['reportes', 'solicitudes', desde, hasta] as const,
  reportePuntualidad: (desde: string, hasta: string) =>
    ['reportes', 'puntualidad', desde, hasta] as const,
  auditoria: (filtros: FiltrosDeAuditoria) => ['auditoria', filtros] as const,
  usuarios: ['usuarios'] as const,
  colaCorreo: (cantidad: number) => ['correo', 'cola', cantidad] as const,
}
