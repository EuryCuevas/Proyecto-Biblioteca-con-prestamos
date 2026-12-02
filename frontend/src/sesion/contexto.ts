import { createContext } from 'react'
import type { UsuarioSesion } from '../api/tipos'

export interface ContextoDeSesion {
  usuario: UsuarioSesion | null
  cargando: boolean
  entrar: (correo: string, contrasena: string) => Promise<void>
  salir: () => Promise<void>
  actualizarUsuario: (usuario: UsuarioSesion) => void
}

export const Contexto = createContext<ContextoDeSesion | null>(null)
