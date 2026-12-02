import type { ReactNode } from 'react'
import { cn } from './cn'
import { tonos, type Tono } from './tonos'

export function Insignia({
  children,
  tono = 'neutro',
  punto = false,
  className,
}: {
  children: ReactNode
  tono?: Tono
  punto?: boolean
  className?: string
}) {
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-[0.7rem] font-semibold whitespace-nowrap',
        tonos[tono],
        className,
      )}
    >
      {punto ? <span className="size-1.5 rounded-full bg-current" aria-hidden /> : null}
      {children}
    </span>
  )
}
