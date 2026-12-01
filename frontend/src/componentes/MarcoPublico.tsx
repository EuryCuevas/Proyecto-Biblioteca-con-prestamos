import { BookOpen, Library, ShieldCheck } from 'lucide-react'
import type { ReactNode } from 'react'

export function MarcoPublico({
  titulo,
  descripcion,
  children,
  pie,
}: {
  titulo: string
  descripcion: string
  children: ReactNode
  pie?: ReactNode
}) {
  return (
    <div className="grid min-h-screen lg:grid-cols-[1.05fr_1fr]">
      <aside className="relative hidden overflow-hidden bg-[#16302d] p-10 text-white lg:flex lg:flex-col lg:justify-between xl:p-14">
        <div
          className="pointer-events-none absolute -right-24 -top-20 size-[28rem] rounded-full border border-white/10"
          aria-hidden
        />
        <div
          className="pointer-events-none absolute -bottom-40 -left-28 size-[30rem] rounded-full bg-[#234743]/70"
          aria-hidden
        />
        <div
          className="pointer-events-none absolute right-16 top-1/3 h-64 w-px bg-gradient-to-b from-transparent via-[#d9a05b]/60 to-transparent"
          aria-hidden
        />

        <div className="relative">
          <div className="flex items-center gap-3">
            <div className="flex size-12 items-center justify-center rounded-2xl bg-[#d9a05b] text-[#16302d]">
              <Library className="size-7" />
            </div>
            <div>
              <p className="font-serif text-2xl leading-tight">Biblioteca</p>
              <p className="text-[0.68rem] font-bold uppercase tracking-[0.22em] text-stone-400">
                ITLA · Programación III
              </p>
            </div>
          </div>

          <div className="mt-20 max-w-xl">
            <p className="text-[0.7rem] font-bold uppercase tracking-[0.24em] text-[#d9a05b]">
              Préstamos, permisos y lectura
            </p>
            <h1 className="mt-4 font-serif text-5xl leading-[1.08] tracking-tight xl:text-6xl">
              Todo el fondo bibliográfico,
              <span className="text-[#d9a05b]"> en un solo lugar.</span>
            </h1>
            <p className="mt-6 max-w-md text-base leading-7 text-stone-300">
              Consulta la disponibilidad, solicita préstamos y da seguimiento a tus
              permisos desde la plataforma de la biblioteca.
            </p>
          </div>
        </div>

        <div className="relative grid max-w-xl grid-cols-3 gap-3">
          {[
            { icono: BookOpen, texto: 'Catálogo vivo' },
            { icono: ShieldCheck, texto: 'Permisos claros' },
            { icono: Library, texto: 'Seguimiento' },
          ].map(({ icono: Icono, texto }) => (
            <div
              key={texto}
              className="rounded-2xl border border-white/10 bg-white/5 px-3 py-3 text-center backdrop-blur"
            >
              <Icono className="mx-auto size-5 text-[#d9a05b]" />
              <p className="mt-2 text-xs font-semibold text-stone-200">{texto}</p>
            </div>
          ))}
        </div>
      </aside>

      <main className="flex items-center justify-center px-4 py-10 sm:px-8">
        <div className="w-full max-w-md">
          <div className="mb-8 flex items-center gap-3 lg:hidden">
            <div className="flex size-11 items-center justify-center rounded-2xl bg-[#16302d] text-[#d9a05b]">
              <Library className="size-6" />
            </div>
            <div>
              <p className="font-serif text-xl leading-tight text-[#16302d]">Biblioteca</p>
              <p className="text-[0.65rem] font-bold uppercase tracking-[0.18em] text-stone-500">
                ITLA · Programación III
              </p>
            </div>
          </div>

          <div className="animar-entrada tarjeta p-6 sm:p-8">
            <p className="etiqueta">Acceso a la plataforma</p>
            <h2 className="mt-2 font-serif text-3xl leading-tight text-[#16302d]">
              {titulo}
            </h2>
            <p className="mt-2 text-sm leading-6 text-stone-600">{descripcion}</p>
            <div className="mt-6">{children}</div>
          </div>

          {pie ? <div className="mt-6 text-center text-sm text-stone-600">{pie}</div> : null}
        </div>
      </main>
    </div>
  )
}
