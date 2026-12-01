import { forwardRef, type ReactNode } from 'react'
import { cn } from './cn'

const base =
  'w-full rounded-xl border bg-white px-3.5 py-2.5 text-sm text-stone-900 shadow-sm outline-none transition placeholder:text-stone-400 focus:border-[#2d6a62] focus:ring-2 focus:ring-[#2d6a62]/20 disabled:bg-stone-100 disabled:text-stone-500'

interface PropsDelCampo {
  etiqueta: string
  htmlFor?: string
  error?: string
  ayuda?: string
  requerido?: boolean
  children: ReactNode
  className?: string
}

export function Campo({
  etiqueta,
  htmlFor,
  error,
  ayuda,
  requerido,
  children,
  className,
}: PropsDelCampo) {
  return (
    <div className={cn('space-y-1.5', className)}>
      <label
        htmlFor={htmlFor}
        className="block text-sm font-semibold text-stone-700"
      >
        {etiqueta}
        {requerido ? <span className="ml-0.5 text-red-600">*</span> : null}
      </label>
      {children}
      {error ? (
        <p className="text-xs font-medium text-red-600" role="alert">
          {error}
        </p>
      ) : ayuda ? (
        <p className="text-xs leading-5 text-stone-500">{ayuda}</p>
      ) : null}
    </div>
  )
}

interface PropsDeEntrada extends React.InputHTMLAttributes<HTMLInputElement> {
  error?: boolean
}

export const Entrada = forwardRef<HTMLInputElement, PropsDeEntrada>(
  function Entrada({ className, error, ...resto }, ref) {
    return (
      <input
        ref={ref}
        className={cn(
          base,
          error ? 'border-red-400 focus:border-red-500 focus:ring-red-500/20' : 'border-stone-300',
          className,
        )}
        {...resto}
      />
    )
  },
)

interface PropsDeSelector extends React.SelectHTMLAttributes<HTMLSelectElement> {
  error?: boolean
}

export const Selector = forwardRef<HTMLSelectElement, PropsDeSelector>(
  function Selector({ className, error, children, ...resto }, ref) {
    return (
      <select
        ref={ref}
        className={cn(
          base,
          'pr-8',
          error ? 'border-red-400 focus:border-red-500 focus:ring-red-500/20' : 'border-stone-300',
          className,
        )}
        {...resto}
      >
        {children}
      </select>
    )
  },
)

interface PropsDeArea extends React.TextareaHTMLAttributes<HTMLTextAreaElement> {
  error?: boolean
}

export const AreaTexto = forwardRef<HTMLTextAreaElement, PropsDeArea>(
  function AreaTexto({ className, error, ...resto }, ref) {
    return (
      <textarea
        ref={ref}
        className={cn(
          base,
          'min-h-24 resize-y',
          error ? 'border-red-400 focus:border-red-500 focus:ring-red-500/20' : 'border-stone-300',
          className,
        )}
        {...resto}
      />
    )
  },
)

export function CampoDeVerificacion({
  etiqueta,
  ...resto
}: React.InputHTMLAttributes<HTMLInputElement> & { etiqueta: string }) {
  return (
    <label className="flex cursor-pointer items-center gap-2 text-sm text-stone-700 select-none">
      <input
        type="checkbox"
        className="size-4 rounded border-stone-300 text-[#16302d] accent-[#16302d]"
        {...resto}
      />
      <span>{etiqueta}</span>
    </label>
  )
}
