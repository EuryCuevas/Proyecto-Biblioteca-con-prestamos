import { Loader2 } from 'lucide-react'
import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { cn } from './cn'

type Variante = 'primario' | 'secundario' | 'fantasma' | 'peligro' | 'ambar'
type Tamano = 'sm' | 'md' | 'lg'

interface Props extends ButtonHTMLAttributes<HTMLButtonElement> {
  variante?: Variante
  tamano?: Tamano
  cargando?: boolean
  bloque?: boolean
  icono?: ReactNode
}

const variantes: Record<Variante, string> = {
  primario:
    'border border-[#16302d] bg-[#16302d] text-white shadow-sm hover:border-[#234743] hover:bg-[#234743] focus-visible:outline-[#16302d]',
  secundario:
    'border border-stone-300 bg-white text-stone-800 shadow-sm hover:border-stone-400 hover:bg-stone-50 focus-visible:outline-stone-500',
  fantasma:
    'border border-transparent bg-transparent text-stone-600 hover:bg-stone-100 hover:text-stone-900 focus-visible:outline-stone-400',
  peligro:
    'border border-red-700 bg-red-700 text-white shadow-sm hover:border-red-800 hover:bg-red-800 focus-visible:outline-red-700',
  ambar:
    'border border-[#b97735] bg-[#c98745] text-white shadow-sm hover:border-[#a96b2c] hover:bg-[#b97735] focus-visible:outline-[#b97735]',
}

const tamanos: Record<Tamano, string> = {
  sm: 'min-h-8 gap-1.5 rounded-lg px-3 py-1.5 text-xs',
  md: 'min-h-10 gap-2 rounded-xl px-4 py-2 text-sm',
  lg: 'min-h-12 gap-2 rounded-xl px-5 py-2.5 text-base',
}

export function Boton({
  variante = 'primario',
  tamano = 'md',
  cargando = false,
  bloque = false,
  icono,
  className,
  children,
  disabled,
  type = 'button',
  ...resto
}: Props) {
  return (
    <button
      type={type}
      className={cn(
        'inline-flex items-center justify-center font-semibold transition focus-visible:outline-2 focus-visible:outline-offset-2 disabled:opacity-50',
        variantes[variante],
        tamanos[tamano],
        bloque && 'w-full',
        className,
      )}
      disabled={disabled || cargando}
      {...resto}
    >
      {cargando ? <Loader2 className="girando size-4" aria-hidden /> : icono}
      {children}
    </button>
  )
}
