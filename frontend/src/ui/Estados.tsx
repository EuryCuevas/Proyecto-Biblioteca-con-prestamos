import { AlertTriangle, Inbox, Loader2 } from 'lucide-react'
import type { ReactNode } from 'react'
import { ErrorApi } from '../api/cliente'
import { Boton } from './Boton'
import { cn } from './cn'

export function mensajeDeError(error: unknown): string {
  if (error instanceof ErrorApi) {
    return error.message
  }

  if (error instanceof Error) {
    return error.message
  }

  return 'Ocurrió un error inesperado.'
}

export function Cargando({
  mensaje = 'Cargando…',
  className,
}: {
  mensaje?: string
  className?: string
}) {
  return (
    <div
      className={cn(
        'flex min-h-40 flex-col items-center justify-center gap-3 text-stone-500',
        className,
      )}
    >
      <Loader2 className="girando size-7 text-[#2d6a62]" aria-hidden />
      <p className="text-sm font-medium">{mensaje}</p>
    </div>
  )
}

export function EstadoVacio({
  titulo,
  descripcion,
  icono,
  accion,
}: {
  titulo: string
  descripcion?: string
  icono?: ReactNode
  accion?: ReactNode
}) {
  return (
    <div className="flex flex-col items-center justify-center gap-3 px-6 py-14 text-center">
      <div className="flex size-14 items-center justify-center rounded-2xl bg-stone-100 text-stone-400">
        {icono ?? <Inbox className="size-7" />}
      </div>
      <div>
        <h3 className="font-serif text-xl text-stone-800">{titulo}</h3>
        {descripcion ? (
          <p className="mx-auto mt-1 max-w-md text-sm leading-6 text-stone-500">
            {descripcion}
          </p>
        ) : null}
      </div>
      {accion}
    </div>
  )
}

export function AlertaDeError({
  error,
  onReintentar,
  className,
}: {
  error: unknown
  onReintentar?: () => void
  className?: string
}) {
  return (
    <div
      className={cn(
        'flex flex-col gap-3 rounded-2xl border border-red-200 bg-red-50 px-4 py-4 text-red-800 sm:flex-row sm:items-center sm:justify-between',
        className,
      )}
      role="alert"
    >
      <div className="flex items-start gap-3">
        <AlertTriangle className="mt-0.5 size-5 shrink-0" aria-hidden />
        <div>
          <p className="text-sm font-semibold">No se pudo completar la consulta</p>
          <p className="mt-0.5 text-sm leading-6 text-red-700">{mensajeDeError(error)}</p>
        </div>
      </div>
      {onReintentar ? (
        <Boton variante="secundario" tamano="sm" onClick={onReintentar}>
          Reintentar
        </Boton>
      ) : null}
    </div>
  )
}
