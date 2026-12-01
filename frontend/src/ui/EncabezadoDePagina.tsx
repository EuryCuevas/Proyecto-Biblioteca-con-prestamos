import type { ReactNode } from 'react'

export function EncabezadoDePagina({
  sobreTitulo,
  titulo,
  descripcion,
  acciones,
}: {
  sobreTitulo?: string
  titulo: string
  descripcion?: string
  acciones?: ReactNode
}) {
  return (
    <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
      <div>
        {sobreTitulo ? <p className="etiqueta mb-2">{sobreTitulo}</p> : null}
        <h1 className="titulo-pagina">{titulo}</h1>
        {descripcion ? <p className="subtitulo-pagina">{descripcion}</p> : null}
      </div>
      {acciones ? <div className="flex shrink-0 flex-wrap gap-2">{acciones}</div> : null}
    </div>
  )
}
