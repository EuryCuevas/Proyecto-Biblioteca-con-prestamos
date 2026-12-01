const formatoFecha = new Intl.DateTimeFormat('es-DO', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
})

const formatoFechaHora = new Intl.DateTimeFormat('es-DO', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

export function formatearFecha(valor?: string | null): string {
  if (!valor) {
    return '—'
  }

  const fecha = new Date(valor)
  return Number.isNaN(fecha.getTime()) ? '—' : formatoFecha.format(fecha)
}

export function formatearFechaHora(valor?: string | null): string {
  if (!valor) {
    return '—'
  }

  const fecha = new Date(valor)
  return Number.isNaN(fecha.getTime()) ? '—' : formatoFechaHora.format(fecha)
}

export function formatearMoneda(valor: number | null | undefined, moneda: 'USD' | 'DOP'): string {
  if (valor === null || valor === undefined) {
    return '—'
  }

  return new Intl.NumberFormat('es-DO', {
    style: 'currency',
    currency: moneda,
    maximumFractionDigits: 2,
  }).format(valor)
}

export function formatearBytes(bytes: number): string {
  if (!Number.isFinite(bytes) || bytes < 0) {
    return '—'
  }

  if (bytes < 1024) {
    return `${bytes} B`
  }

  const unidades = ['KB', 'MB', 'GB']
  let valor = bytes / 1024
  let indice = 0

  while (valor >= 1024 && indice < unidades.length - 1) {
    valor /= 1024
    indice += 1
  }

  return `${valor.toFixed(valor >= 10 ? 0 : 1)} ${unidades[indice]}`
}

export function fechaLocalParaInput(fecha = new Date()): string {
  const anio = fecha.getFullYear()
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')
  return `${anio}-${mes}-${dia}`
}

export function sumarDias(fecha: Date, dias: number): Date {
  const copia = new Date(fecha)
  copia.setDate(copia.getDate() + dias)
  return copia
}

export function iniciales(nombre: string): string {
  const partes = nombre
    .trim()
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)

  return partes.map((parte) => parte[0]?.toUpperCase() ?? '').join('') || '?'
}

export function etiquetaDeRol(rol: string): string {
  return rol === 'Administrador' ? 'Administrador' : 'Estándar'
}

export function describirOperacion(operacion: string): string {
  switch (operacion) {
    case 'prestamos.especial':
      return 'Préstamo especial'
    case 'documentos.subir':
      return 'Subir documentos'
    case 'documentos.descargar':
      return 'Descargar documentos'
    case 'documentos.eliminar':
      return 'Eliminar documentos'
    case 'prestamos.aprobar':
      return 'Aprobar préstamos'
    default:
      return operacion
  }
}

export function acortarId(id: string): string {
  return id.length > 12 ? `${id.slice(0, 8)}…${id.slice(-4)}` : id
}

export function nombreDeArchivoSeguro(nombre: string): string {
  return nombre.replace(/[\\/:*?"<>|]/g, '_')
}
