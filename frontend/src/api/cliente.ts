const CLAVE_TOKEN = 'biblioteca.token'

// En desarrollo todo pasa por /api para que el proxy de Vite no confunda las rutas
// del cliente (/catalogo, /mis-prestamos...) con las de la API. En la entrega el
// build se sirve desde el mismo origen y la base vacía significa "mismo servidor".
const BASE =
  import.meta.env.VITE_API_BASE_URL ?? (import.meta.env.DEV ? '/api' : '')

export class ErrorApi extends Error {
  readonly estado: number
  readonly codigo?: string

  constructor(estado: number, mensaje: string, codigo?: string) {
    super(mensaje)
    this.name = 'ErrorApi'
    this.estado = estado
    this.codigo = codigo
  }
}

export function obtenerToken(): string | null {
  try {
    return localStorage.getItem(CLAVE_TOKEN)
  } catch {
    return null
  }
}

export function guardarToken(token: string): void {
  try {
    localStorage.setItem(CLAVE_TOKEN, token)
  } catch {
    // El navegador puede bloquear el almacenamiento; la sesión seguirá en memoria
    // hasta que se recargue la página.
  }
}

export function borrarToken(): void {
  try {
    localStorage.removeItem(CLAVE_TOKEN)
  } catch {
    // Ídem.
  }
}

function mensajeDeEstado(estado: number): string {
  switch (estado) {
    case 400:
      return 'La petición no es válida. Revisa los datos enviados.'
    case 401:
      return 'Tu sesión no es válida o ha vencido. Inicia sesión de nuevo.'
    case 403:
      return 'No tienes permisos para realizar esta operación.'
    case 404:
      return 'No se encontró el recurso solicitado.'
    case 409:
      return 'La operación entra en conflicto con el estado actual.'
    case 422:
      return 'La operación no se pudo completar con los datos actuales.'
    default:
      return 'Ocurrió un error inesperado. Inténtalo de nuevo.'
  }
}

async function mensajeDeRespuesta(respuesta: Response): Promise<{ mensaje: string; codigo?: string }> {
  const tipo = respuesta.headers.get('content-type') ?? ''

  if (!tipo.includes('json')) {
    return { mensaje: mensajeDeEstado(respuesta.status) }
  }

  try {
    const cuerpo = (await respuesta.json()) as {
      title?: string
      detail?: string
      codigo?: string
      mensaje?: string
    }

    return {
      mensaje:
        cuerpo.title ??
        cuerpo.detail ??
        cuerpo.mensaje ??
        mensajeDeEstado(respuesta.status),
      codigo: cuerpo.codigo,
    }
  } catch {
    return { mensaje: mensajeDeEstado(respuesta.status) }
  }
}

interface OpcionesDePeticion {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  cuerpo?: unknown
  formulario?: FormData
  signal?: AbortSignal
}

export async function peticion<T>(
  ruta: string,
  opciones: OpcionesDePeticion = {},
): Promise<T> {
  const cabeceras = new Headers()
  const token = obtenerToken()
  let cuerpo: BodyInit | undefined

  if (token) {
    cabeceras.set('Authorization', `Bearer ${token}`)
  }

  if (opciones.formulario) {
    cuerpo = opciones.formulario
  } else if (opciones.cuerpo !== undefined) {
    cabeceras.set('Content-Type', 'application/json')
    cuerpo = JSON.stringify(opciones.cuerpo)
  }

  const respuesta = await fetch(`${BASE}${ruta}`, {
    method: opciones.method ?? (cuerpo ? 'POST' : 'GET'),
    headers: cabeceras,
    body: cuerpo,
    signal: opciones.signal,
  })

  if (!respuesta.ok) {
    if (respuesta.status === 401 && token) {
      borrarToken()
      window.dispatchEvent(new Event('biblioteca:sesion-expirada'))
    }

    const { mensaje, codigo } = await mensajeDeRespuesta(respuesta)
    throw new ErrorApi(respuesta.status, mensaje, codigo)
  }

  if (respuesta.status === 204) {
    return undefined as T
  }

  const tipo = respuesta.headers.get('content-type') ?? ''
  if (tipo.includes('json')) {
    return (await respuesta.json()) as T
  }

  return (await respuesta.text()) as T
}

export async function descargarArchivo(
  ruta: string,
): Promise<{ blob: Blob; nombre: string | null }> {
  const cabeceras = new Headers()
  const token = obtenerToken()

  if (token) {
    cabeceras.set('Authorization', `Bearer ${token}`)
  }

  const respuesta = await fetch(`${BASE}${ruta}`, { headers: cabeceras })

  if (!respuesta.ok) {
    if (respuesta.status === 401 && token) {
      borrarToken()
      window.dispatchEvent(new Event('biblioteca:sesion-expirada'))
    }

    const { mensaje, codigo } = await mensajeDeRespuesta(respuesta)
    throw new ErrorApi(respuesta.status, mensaje, codigo)
  }

  const disposicion = respuesta.headers.get('content-disposition') ?? ''
  const coincidencia = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposicion)

  return {
    blob: await respuesta.blob(),
    nombre: coincidencia ? decodeURIComponent(coincidencia[1]) : null,
  }
}

export function construirConsulta(
  valores: Record<string, string | number | boolean | undefined | null>,
): string {
  const parametros = new URLSearchParams()

  for (const [clave, valor] of Object.entries(valores)) {
    if (valor === undefined || valor === null || valor === '') {
      continue
    }

    parametros.set(clave, String(valor))
  }

  const consulta = parametros.toString()
  return consulta ? `?${consulta}` : ''
}
