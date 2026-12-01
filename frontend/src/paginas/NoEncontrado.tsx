import { BookX, Home } from 'lucide-react'
import { Link } from 'react-router-dom'

export function PaginaNoEncontrada() {
  return (
    <div className="flex min-h-[60vh] flex-col items-center justify-center text-center">
      <div className="flex size-16 items-center justify-center rounded-3xl bg-stone-100 text-stone-400">
        <BookX className="size-8" />
      </div>
      <p className="mt-5 font-serif text-5xl text-[#16302d]">404</p>
      <h1 className="mt-2 font-serif text-2xl text-stone-800">Esta página no está en el catálogo</h1>
      <p className="mt-2 max-w-md text-sm leading-6 text-stone-500">
        La dirección que abriste no existe o cambió de lugar. Vuelve al inicio para seguir
        consultando la biblioteca.
      </p>
      <Link
        to="/"
        className="mt-6 inline-flex min-h-10 items-center gap-2 rounded-xl bg-[#16302d] px-4 py-2 text-sm font-semibold text-white transition hover:bg-[#234743]"
      >
        <Home className="size-4" />
        Volver al inicio
      </Link>
    </div>
  )
}
