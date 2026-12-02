import type {
  EstadoCorreo,
  EstadoPrestamo,
  EstadoSolicitud,
  Rol,
} from '../api/tipos'

export type Tono =
  | 'neutro'
  | 'verde'
  | 'ambar'
  | 'rojo'
  | 'azul'
  | 'morado'
  | 'gris'

export const tonos: Record<Tono, string> = {
  neutro: 'border-stone-200 bg-stone-100 text-stone-700',
  verde: 'border-emerald-200 bg-emerald-50 text-emerald-800',
  ambar: 'border-amber-200 bg-amber-50 text-amber-800',
  rojo: 'border-red-200 bg-red-50 text-red-700',
  azul: 'border-sky-200 bg-sky-50 text-sky-800',
  morado: 'border-violet-200 bg-violet-50 text-violet-800',
  gris: 'border-slate-200 bg-slate-100 text-slate-700',
}

export function tonoDePrestamo(estado: EstadoPrestamo): Tono {
  switch (estado) {
    case 'Activo':
      return 'verde'
    case 'Solicitado':
      return 'ambar'
    case 'Devuelto':
      return 'azul'
    case 'Rechazado':
      return 'rojo'
    case 'Perdido':
      return 'morado'
  }
}

export function tonoDeSolicitud(estado: EstadoSolicitud): Tono {
  switch (estado) {
    case 'Pendiente':
      return 'ambar'
    case 'Aprobada':
    case 'Aplicada':
      return 'verde'
    case 'Rechazada':
      return 'rojo'
  }
}

export function tonoDeCorreo(estado: EstadoCorreo): Tono {
  switch (estado) {
    case 'Pendiente':
    case 'Enviando':
      return 'ambar'
    case 'Enviado':
      return 'verde'
    case 'Fallido':
      return 'rojo'
  }
}

export function tonoDeRol(rol: Rol): Tono {
  return rol === 'Administrador' ? 'morado' : 'azul'
}
