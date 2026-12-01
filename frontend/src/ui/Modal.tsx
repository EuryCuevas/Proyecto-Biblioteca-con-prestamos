import { X } from 'lucide-react'
import { useEffect, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from './cn'

const anchos = {
  sm: 'max-w-md',
  md: 'max-w-xl',
  lg: 'max-w-3xl',
  xl: 'max-w-5xl',
}

export function Modal({
  abierto,
  titulo,
  descripcion,
  onCerrar,
  children,
  ancho = 'md',
}: {
  abierto: boolean
  titulo: string
  descripcion?: string
  onCerrar: () => void
  children: ReactNode
  ancho?: keyof typeof anchos
}) {
  const botonDeCierre = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!abierto) {
      return
    }

    const alPresionar = (evento: KeyboardEvent) => {
      if (evento.key === 'Escape') {
        onCerrar()
      }
    }

    const overflowAnterior = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    window.addEventListener('keydown', alPresionar)
    botonDeCierre.current?.focus()

    return () => {
      document.body.style.overflow = overflowAnterior
      window.removeEventListener('keydown', alPresionar)
    }
  }, [abierto, onCerrar])

  if (!abierto) {
    return null
  }

  return createPortal(
    <div
      className="fixed inset-0 z-50 flex items-end justify-center bg-[#0d1f1d]/55 p-0 backdrop-blur-sm sm:items-center sm:p-6"
      onMouseDown={(evento) => {
        if (evento.target === evento.currentTarget) {
          onCerrar()
        }
      }}
    >
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="titulo-del-modal"
        className={cn(
          'animar-entrada max-h-[92vh] w-full overflow-y-auto rounded-t-3xl border border-stone-200 bg-[#fbf9f4] p-5 shadow-2xl sm:rounded-3xl sm:p-6',
          anchos[ancho],
        )}
      >
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2
              id="titulo-del-modal"
              className="font-serif text-2xl leading-tight text-[#16302d]"
            >
              {titulo}
            </h2>
            {descripcion ? (
              <p className="mt-1.5 text-sm leading-6 text-stone-600">{descripcion}</p>
            ) : null}
          </div>
          <button
            ref={botonDeCierre}
            type="button"
            onClick={onCerrar}
            className="rounded-full p-2 text-stone-500 transition hover:bg-stone-200/70 hover:text-stone-800 focus-visible:outline-2 focus-visible:outline-stone-500"
            aria-label="Cerrar"
          >
            <X className="size-5" />
          </button>
        </div>
        <div className="mt-5">{children}</div>
      </div>
    </div>,
    document.body,
  )
}
