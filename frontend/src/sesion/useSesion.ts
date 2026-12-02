import { useContext } from 'react'
import { Contexto, type ContextoDeSesion } from './contexto'

export function useSesion(): ContextoDeSesion {
  const contexto = useContext(Contexto)

  if (!contexto) {
    throw new Error('useSesion debe usarse dentro de ProveedorDeSesion.')
  }

  return contexto
}
