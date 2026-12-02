import { useContext } from 'react'
import { Contexto, type ContextoDeAvisos } from './contextoDeAvisos'

export function useAvisos(): ContextoDeAvisos {
  const contexto = useContext(Contexto)

  if (!contexto) {
    throw new Error('useAvisos debe usarse dentro de ProveedorDeAvisos.')
  }

  return contexto
}
