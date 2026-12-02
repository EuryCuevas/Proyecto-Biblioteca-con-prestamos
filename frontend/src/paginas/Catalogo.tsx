import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  BookCopy,
  BookOpen,
  CheckCircle2,
  KeyRound,
  Search,
  SlidersHorizontal,
  Sparkles,
} from 'lucide-react'
import { useDeferredValue, useState } from 'react'
import {
  claves,
  listarEjemplares,
  listarRecursos,
  solicitarPrestamo,
  solicitarPrestamoEspecial,
} from '../api/servicios'
import type { EjemplarDeCatalogo, RecursoDeCatalogo } from '../api/tipos'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { CampoDeVerificacion, Entrada } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { Modal } from '../ui/Modal'

export function PaginaCatalogo() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const [texto, setTexto] = useState('')
  const [soloDisponibles, setSoloDisponibles] = useState(false)
  const [recursoAbierto, setRecursoAbierto] = useState<RecursoDeCatalogo | null>(null)
  const textoDiferido = useDeferredValue(texto)

  const recursos = useQuery({
    queryKey: claves.recursos(textoDiferido.trim(), soloDisponibles),
    queryFn: () => listarRecursos(textoDiferido.trim(), soloDisponibles),
  })

  const ejemplares = useQuery({
    queryKey: claves.ejemplares(recursoAbierto?.id ?? ''),
    queryFn: () => listarEjemplares(recursoAbierto!.id),
    enabled: Boolean(recursoAbierto),
  })

  const invalidar = async () => {
    await Promise.all([
      clienteDeConsultas.invalidateQueries({ queryKey: ['catalogo'] }),
      clienteDeConsultas.invalidateQueries({ queryKey: ['prestamos'] }),
      clienteDeConsultas.invalidateQueries({ queryKey: claves.notificaciones }),
    ])
  }

  const solicitud = useMutation({
    mutationFn: (ejemplarId: string) => solicitarPrestamo(ejemplarId),
    onSuccess: async () => {
      mostrar('Solicitud enviada. Un administrador debe aprobarla.', 'exito')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const solicitudEspecial = useMutation({
    mutationFn: (ejemplarId: string) => solicitarPrestamoEspecial(ejemplarId),
    onSuccess: async () => {
      mostrar('Solicitud especial enviada para revisión.', 'exito')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const enviando = solicitud.isPending || solicitudEspecial.isPending

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Colección"
        titulo="Catálogo de la biblioteca"
        descripcion="Explora los títulos disponibles, consulta sus ejemplares y solicita el préstamo que necesites."
      />

      <div className="tarjeta flex flex-col gap-4 p-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="relative flex-1">
          <Search className="pointer-events-none absolute left-3.5 top-1/2 size-4 -translate-y-1/2 text-stone-400" />
          <Entrada
            value={texto}
            onChange={(evento) => setTexto(evento.target.value)}
            placeholder="Buscar por título, autor, ISBN o género…"
            className="pl-10"
            aria-label="Buscar en el catálogo"
          />
        </div>
        <div className="flex items-center gap-4">
          <CampoDeVerificacion
            etiqueta="Solo disponibles"
            checked={soloDisponibles}
            onChange={(evento) => setSoloDisponibles(evento.target.checked)}
          />
          <span className="hidden items-center gap-1.5 text-xs text-stone-500 sm:inline-flex">
            <SlidersHorizontal className="size-3.5" />
            {recursos.isFetching ? 'Actualizando…' : `${recursos.data?.length ?? 0} títulos`}
          </span>
        </div>
      </div>

      {recursos.isError ? (
        <AlertaDeError error={recursos.error} onReintentar={() => recursos.refetch()} />
      ) : recursos.isPending ? (
        <Cargando mensaje="Buscando en el catálogo…" />
      ) : recursos.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="No encontramos títulos"
            descripcion="Prueba con otro término o desactiva el filtro de disponibilidad."
            icono={<BookOpen className="size-7" />}
          />
        </div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {recursos.data.map((recurso, indice) => {
            const disponible = recurso.ejemplaresDisponibles > 0
            return (
              <article
                key={recurso.id}
                className="tarjeta group flex flex-col overflow-hidden transition hover:-translate-y-0.5 hover:border-stone-300"
              >
                <div
                  className={`relative flex h-28 items-end justify-between overflow-hidden px-4 py-3 text-white ${
                    [
                      'bg-[#16302d]',
                      'bg-[#2d5f58]',
                      'bg-[#6d4c33]',
                      'bg-[#3d525f]',
                    ][indice % 4]
                  }`}
                >
                  <BookOpen className="absolute -right-3 -top-4 size-24 rotate-12 text-white/10" />
                  <div className="relative">
                    <p className="text-[0.65rem] font-bold uppercase tracking-[0.2em] text-white/60">
                      {recurso.genero ?? 'Colección general'}
                    </p>
                    <p className="mt-1 text-xs font-semibold text-white/80">
                      {recurso.editorial ?? 'Sin editorial'}
                      {recurso.anioPublicacion ? ` · ${recurso.anioPublicacion}` : ''}
                    </p>
                  </div>
                  <Insignia
                    tono={disponible ? 'verde' : 'rojo'}
                    className="relative border-white/20 bg-white/90"
                  >
                    {disponible ? 'Disponible' : 'Sin copias'}
                  </Insignia>
                </div>

                <div className="flex flex-1 flex-col p-4">
                  <h2 className="font-serif text-xl leading-tight text-[#16302d]">
                    {recurso.titulo}
                  </h2>
                  <p className="mt-1 text-sm text-stone-600">{recurso.autor}</p>

                  <div className="mt-3 flex items-center gap-4 text-xs text-stone-500">
                    <span className="inline-flex items-center gap-1.5">
                      <BookCopy className="size-3.5" />
                      {recurso.ejemplaresDisponibles} de {recurso.ejemplaresTotales} libres
                    </span>
                    {recurso.isbn ? <span>ISBN {recurso.isbn}</span> : null}
                  </div>

                  <div className="mt-4 flex flex-1 items-end justify-between gap-2">
                    <Boton
                      variante="secundario"
                      tamano="sm"
                      onClick={() => setRecursoAbierto(recurso)}
                    >
                      Ver ejemplares
                    </Boton>
                    <Boton
                      tamano="sm"
                      disabled={!disponible || enviando}
                      onClick={() => {
                        if (recurso.ejemplaresDisponibles > 0) {
                          setRecursoAbierto(recurso)
                        }
                      }}
                    >
                      Solicitar
                    </Boton>
                  </div>
                </div>
              </article>
            )
          })}
        </div>
      )}

      <Modal
        abierto={Boolean(recursoAbierto)}
        onCerrar={() => setRecursoAbierto(null)}
        titulo={recursoAbierto?.titulo ?? 'Ejemplares'}
        descripcion={
          recursoAbierto
            ? `${recursoAbierto.autor} · ${recursoAbierto.ejemplaresDisponibles} de ${recursoAbierto.ejemplaresTotales} ejemplares libres`
            : undefined
        }
        ancho="lg"
      >
        {recursoAbierto ? (
          <div className="space-y-5">
            <div className="grid gap-2 text-sm sm:grid-cols-2">
              <p className="rounded-xl bg-white px-3 py-2 text-stone-600">
                <span className="font-semibold text-stone-800">ISBN:</span>{' '}
                {recursoAbierto.isbn ?? '—'}
              </p>
              <p className="rounded-xl bg-white px-3 py-2 text-stone-600">
                <span className="font-semibold text-stone-800">Editorial:</span>{' '}
                {recursoAbierto.editorial ?? '—'}
              </p>
              <p className="rounded-xl bg-white px-3 py-2 text-stone-600">
                <span className="font-semibold text-stone-800">Género:</span>{' '}
                {recursoAbierto.genero ?? '—'}
              </p>
              <p className="rounded-xl bg-white px-3 py-2 text-stone-600">
                <span className="font-semibold text-stone-800">Año:</span>{' '}
                {recursoAbierto.anioPublicacion ?? '—'}
              </p>
            </div>

            {ejemplares.isError ? (
              <AlertaDeError error={ejemplares.error} onReintentar={() => ejemplares.refetch()} />
            ) : ejemplares.isPending ? (
              <Cargando mensaje="Consultando ejemplares…" className="min-h-24" />
            ) : ejemplares.data.length === 0 ? (
              <EstadoVacio
                titulo="Sin ejemplares registrados"
                descripcion="Este título todavía no tiene copias en el catálogo."
                icono={<BookCopy className="size-7" />}
              />
            ) : (
              <ul className="divide-y divide-stone-200 overflow-hidden rounded-2xl border border-stone-200 bg-white">
                {ejemplares.data.map((ejemplar) => (
                  <FilaDeEjemplar
                    key={ejemplar.id}
                    ejemplar={ejemplar}
                    enviando={enviando}
                    onSolicitar={(id) => solicitud.mutate(id)}
                    onSolicitarEspecial={(id) => solicitudEspecial.mutate(id)}
                  />
                ))}
              </ul>
            )}

            <div className="flex items-start gap-3 rounded-2xl border border-amber-200 bg-amber-50 px-4 py-3 text-xs leading-5 text-amber-900">
              <KeyRound className="mt-0.5 size-4 shrink-0" />
              <p>
                La <strong>solicitud especial</strong> requiere un permiso aprobado. Si aún no
                lo tienes, pídelo en <span className="font-semibold">Permisos</span> y un
                administrador lo revisará.
              </p>
            </div>
          </div>
        ) : null}
      </Modal>
    </div>
  )
}

function FilaDeEjemplar({
  ejemplar,
  enviando,
  onSolicitar,
  onSolicitarEspecial,
}: {
  ejemplar: EjemplarDeCatalogo
  enviando: boolean
  onSolicitar: (id: string) => void
  onSolicitarEspecial: (id: string) => void
}) {
  return (
    <li className="flex flex-col gap-3 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex items-center gap-3">
        <span
          className={`flex size-9 items-center justify-center rounded-xl ${
            ejemplar.disponible ? 'bg-emerald-50 text-emerald-700' : 'bg-stone-100 text-stone-400'
          }`}
        >
          {ejemplar.disponible ? (
            <CheckCircle2 className="size-4" />
          ) : (
            <BookCopy className="size-4" />
          )}
        </span>
        <div>
          <p className="text-sm font-semibold text-stone-800">Ejemplar {ejemplar.codigo}</p>
          <p className="text-xs text-stone-500">
            {ejemplar.retirado
              ? 'Retirado del catálogo'
              : ejemplar.disponible
                ? 'Listo para préstamo'
                : 'Prestado en este momento'}
          </p>
        </div>
      </div>

      <div className="flex flex-wrap gap-2">
        <Boton
          tamano="sm"
          disabled={!ejemplar.disponible || enviando}
          onClick={() => onSolicitar(ejemplar.id)}
          icono={<Sparkles className="size-3.5" />}
        >
          Solicitar
        </Boton>
        <Boton
          variante="secundario"
          tamano="sm"
          disabled={!ejemplar.disponible || enviando}
          onClick={() => onSolicitarEspecial(ejemplar.id)}
          icono={<KeyRound className="size-3.5" />}
        >
          Especial
        </Boton>
      </div>
    </li>
  )
}
