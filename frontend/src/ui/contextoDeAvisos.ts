import { createContext } from 'react'

export type Tipo = 'exito' | 'error' | 'info'

export interface Aviso {
  id: number
  mensaje: string
  tipo: Tipo
}

export interface ContextoDeAvisos {
  mostrar: (mensaje: string, tipo?: Tipo) => void
}

export const Contexto = createContext<ContextoDeAvisos | null>(null)
