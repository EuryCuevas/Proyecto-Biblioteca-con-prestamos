import { useQueryClient } from '@tanstack/react-query'
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useState,
  type ReactNode,
} from 'react'
import { borrarToken, guardarToken, obtenerToken } from '../api/cliente'
import {
  cerrarSesion as cerrarSesionEnApi,
  consultarYo,
  iniciarSesion,
} from '../api/servicios'
import type { UsuarioSesion } from '../api/tipos'

interface ContextoDeSesion {
  usuario: UsuarioSesion | null
  cargando: boolean
  entrar: (correo: string, contrasena: string) => Promise<void>
  salir: () => Promise<void>
  actualizarUsuario: (usuario: UsuarioSesion) => void
}

const Contexto = createContext<ContextoDeSesion | null>(null)

export function ProveedorDeSesion({ children }: { children: ReactNode }) {
  const clienteDeConsultas = useQueryClient()
  const [usuario, setUsuario] = useState<UsuarioSesion | null>(null)
  const [cargando, setCargando] = useState(() => Boolean(obtenerToken()))

  useEffect(() => {
    let vigente = true

    if (!obtenerToken()) {
      return () => {
        vigente = false
      }
    }

    consultarYo()
      .then((datos) => {
        if (vigente) {
          setUsuario(datos)
        }
      })
      .catch(() => {
        borrarToken()
        if (vigente) {
          setUsuario(null)
        }
      })
      .finally(() => {
        if (vigente) {
          setCargando(false)
        }
      })

    return () => {
      vigente = false
    }
  }, [])

  useEffect(() => {
    const alExpirar = () => {
      setUsuario(null)
      setCargando(false)
      clienteDeConsultas.clear()
    }

    window.addEventListener('biblioteca:sesion-expirada', alExpirar)
    return () => window.removeEventListener('biblioteca:sesion-expirada', alExpirar)
  }, [clienteDeConsultas])

  const entrar = useCallback(
    async (correo: string, contrasena: string) => {
      const respuesta = await iniciarSesion(correo, contrasena)
      guardarToken(respuesta.token)

      try {
        const datos = await consultarYo()
        clienteDeConsultas.clear()
        setUsuario(datos)
        setCargando(false)
      } catch (error) {
        borrarToken()
        setUsuario(null)
        throw error
      }
    },
    [clienteDeConsultas],
  )

  const salir = useCallback(async () => {
    try {
      await cerrarSesionEnApi()
    } catch {
      // Cerrar en el servidor es best-effort: la sesión local se limpia igual.
    } finally {
      borrarToken()
      setUsuario(null)
      clienteDeConsultas.clear()
    }
  }, [clienteDeConsultas])

  const actualizarUsuario = useCallback((datos: UsuarioSesion) => {
    setUsuario(datos)
  }, [])

  return (
    <Contexto.Provider
      value={{ usuario, cargando, entrar, salir, actualizarUsuario }}
    >
      {children}
    </Contexto.Provider>
  )
}

export function useSesion(): ContextoDeSesion {
  const contexto = useContext(Contexto)

  if (!contexto) {
    throw new Error('useSesion debe usarse dentro de ProveedorDeSesion.')
  }

  return contexto
}
