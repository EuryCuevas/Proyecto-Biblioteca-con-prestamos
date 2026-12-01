export type Rol = 'Estandar' | 'Administrador'

export type EstadoPrestamo =
  | 'Solicitado'
  | 'Activo'
  | 'Devuelto'
  | 'Rechazado'
  | 'Perdido'

export type EstadoSolicitud = 'Pendiente' | 'Aprobada' | 'Rechazada' | 'Aplicada'

export type EstadoCorreo = 'Pendiente' | 'Enviando' | 'Enviado' | 'Fallido'

export interface UsuarioSesion {
  id: string
  nombre: string
  correo?: string
  rol: Rol
  activo?: boolean
}

export interface RespuestaInicioSesion {
  token: string
  usuario: {
    id: string
    nombre: string
    rol: Rol
  }
  expiraEn: string
}

export interface RecursoDeCatalogo {
  id: string
  titulo: string
  autor: string
  isbn: string | null
  editorial: string | null
  anioPublicacion: number | null
  genero: string | null
  costoReposicionUsd: number | null
  ejemplaresTotales: number
  ejemplaresDisponibles: number
}

export interface EjemplarDeCatalogo {
  id: string
  codigo: string
  retirado: boolean
  disponible: boolean
}

export interface Socio {
  id: string
  usuarioId: string
  numeroSocio: string
  altaEn: string
  activo: boolean
  limitePrestamosSimultaneos: number
  limitePrestamosVencidos: number
}

export interface Prestamo {
  id: string
  socioId: string
  numeroSocio: string
  ejemplarId: string
  ejemplarCodigo: string
  recursoId: string
  recursoTitulo: string
  estado: EstadoPrestamo
  solicitadoEn: string
  entregadoEn: string | null
  resueltoEn: string | null
  fechaLimite: string | null
  motivo: string | null
  multaUsd: number | null
  tasaUsada: number | null
  multaDop: number | null
  multaCalculadaEn: string | null
}

export interface PrestamoDeAccion {
  id: string
  socioId: string
  ejemplarId: string
  estado: EstadoPrestamo
  solicitadoEn: string
  entregadoEn: string | null
  resueltoEn: string | null
  fechaLimite: string | null
  motivo: string | null
  multaUsd: number | null
  tasaUsada: number | null
  multaDop: number | null
  multaCalculadaEn: string | null
}

export interface SolicitudDePermiso {
  id: string
  solicitanteId: string
  operacion: string
  estado: EstadoSolicitud
  creadaEn: string
  aprobadaEn: string | null
  aplicadaEn: string | null
  rechazadaEn: string | null
  motivoRechazo: string | null
}

export interface Notificacion {
  id: string
  usuarioId: string
  tipo: string
  titulo: string
  cuerpo: string
  leida: boolean
  creadaEn: string
  leidaEn: string | null
  referenciaId: string | null
}

export interface Documento {
  id: string
  nombre: string
  tipo: string
  tamanoEnBytes: number
  subidoEn: string
  subidoPorId: string
  eliminadoEn: string | null
}

export interface FilaSolicitudesPorEstado {
  estado: EstadoSolicitud
  total: number
}

export interface FilaPuntualidadPorEditorial {
  editorial: string
  total: number
  aTiempo: number
  porcentajeATiempo: number
}

export interface RegistroDeAuditoria {
  id: string
  usuarioQueActuo: string
  accion: string
  entidadAfectada: string
  entidadId: string
  fechaHora: string
  valorAnterior: string
  valorNuevo: string
}

export interface CorreoEnCola {
  id: string
  destinatario: string
  asunto: string
  cuerpo: string
  estado: EstadoCorreo
  intentos: number
  creadoEn: string
  fechaEnvio: string | null
  ultimoError: string | null
  plantilla: string | null
  datoPlantilla: string | null
}

export interface UsuarioAdministrado {
  id: string
  nombre: string
  correo: string
  rol: Rol
  activo: boolean
  creadoEn: string
  passwordCambiadoEn: string | null
}

export interface CambioDeRol {
  usuarioId: string
  rolAnterior: Rol
  rolNuevo: Rol
  sesionesCerradas: number
}

export interface CambioDeEstado {
  usuarioId: string
  activo: boolean
  sesionesCerradas: number
}

export interface FiltrosDePrestamos {
  estado?: EstadoPrestamo
}

export interface FiltrosDeAuditoria {
  usuarioId?: string
  entidad?: string
  desde?: string
  hasta?: string
}

export const ESTADOS_PRESTAMO: EstadoPrestamo[] = [
  'Solicitado',
  'Activo',
  'Devuelto',
  'Rechazado',
  'Perdido',
]

export const ENTIDADES_AUDITADAS = [
  'SolicitudPermiso',
  'Documento',
  'Usuario',
  'CodigoRecuperacion',
] as const

export const ETIQUETAS_ESTADO_PRESTAMO: Record<EstadoPrestamo, string> = {
  Solicitado: 'Solicitado',
  Activo: 'En préstamo',
  Devuelto: 'Devuelto',
  Rechazado: 'Rechazado',
  Perdido: 'Perdido',
}

export const ETIQUETAS_ESTADO_SOLICITUD: Record<EstadoSolicitud, string> = {
  Pendiente: 'Pendiente',
  Aprobada: 'Aprobada',
  Rechazada: 'Rechazada',
  Aplicada: 'Aplicada',
}

export const ETIQUETAS_ESTADO_CORREO: Record<EstadoCorreo, string> = {
  Pendiente: 'Pendiente',
  Enviando: 'Enviando',
  Enviado: 'Enviado',
  Fallido: 'Fallido',
}
