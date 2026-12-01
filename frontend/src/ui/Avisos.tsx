import { AlertTriangle, CheckCircle2, Info, X } from 'lucide-react'
import {
  createContext,
  useCallback,
  useContext,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { cn } from './cn'

type Tipo = 'exito' | 'error' | 'info'

interface Aviso {
  id: number
  mensaje: string
  tipo: Tipo
}

interface ContextoDeAvisos {
  mostrar: (mensaje: string, tipo?: Tipo) => void
}

const Contexto = createContext<ContextoDeAvisos | null>(null)

const estilos: Record<Tipo, string> = {
  exito: 'border-emerald-200 bg-emerald-50 text-emerald-900',
  error: 'border-red-200 bg-red-50 text-red-900',
  info: 'border-sky-200 bg-sky-50 text-sky-900',
}

const iconos = {
  exito: CheckCircle2,
  error: AlertTriangle,
  info: Info,
}

export function ProveedorDeAvisos({ children }: { children: ReactNode }) {
  const [avisos, setAvisos] = useState<Aviso[]>([])
  const siguienteId = useRef(1)

  const quitar = useCallback((id: number) => {
    setAvisos((actuales) => actuales.filter((aviso) => aviso.id !== id))
  }, [])

  const mostrar = useCallback(
    (mensaje: string, tipo: Tipo = 'info') => {
      const id = siguienteId.current++
      setAvisos((actuales) => [...actuales.slice(-3), { id, mensaje, tipo }])
      window.setTimeout(() => quitar(id), 5500)
    },
    [quitar],
  )

  return (
    <Contexto.Provider value={{ mostrar }}>
      {children}
      <div
        className="pointer-events-none fixed inset-x-0 top-4 z-[60] flex flex-col items-center gap-2 px-4 sm:items-end sm:pr-6"
        aria-live="polite"
        aria-atomic="false"
      >
        {avisos.map((aviso) => {
          const Icono = iconos[aviso.tipo]
          return (
            <div
              key={aviso.id}
              className={cn(
                'animar-entrada pointer-events-auto flex w-full max-w-md items-start gap-3 rounded-2xl border px-4 py-3 shadow-lg',
                estilos[aviso.tipo],
              )}
              role="status"
            >
              <Icono className="mt-0.5 size-5 shrink-0" aria-hidden />
              <p className="flex-1 text-sm font-medium leading-6">{aviso.mensaje}</p>
              <button
                type="button"
                onClick={() => quitar(aviso.id)}
                className="rounded-full p-1 opacity-60 transition hover:bg-black/5 hover:opacity-100"
                aria-label="Cerrar aviso"
              >
                <X className="size-4" />
              </button>
            </div>
          )
        })}
      </div>
    </Contexto.Provider>
  )
}

export function useAvisos(): ContextoDeAvisos {
  const contexto = useContext(Contexto)

  if (!contexto) {
    throw new Error('useAvisos debe usarse dentro de ProveedorDeAvisos.')
  }

  return contexto
}
