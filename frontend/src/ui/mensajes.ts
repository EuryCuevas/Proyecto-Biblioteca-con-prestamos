import { ErrorApi } from '../api/cliente'

export function mensajeDeError(error: unknown): string {
  if (error instanceof ErrorApi) {
    return error.message
  }

  if (error instanceof Error) {
    return error.message
  }

  return 'Ocurrió un error inesperado.'
}
