import { useQuery } from '@tanstack/react-query'
import {
  ArrowRight,
  Bell,
  BookOpen,
  ClipboardList,
  Library,
  Sparkles,
  TriangleAlert,
} from 'lucide-react'
import { Link } from 'react-router-dom'
import {
  claves,
  listarMisPrestamos,
  listarNotificaciones,
  listarRecursos,
  listarSolicitudesMias,
} from '../api/servicios'
import { ETIQUETAS_ESTADO_PRESTAMO } from '../api/tipos'
import { useSesion } from '../sesion/useSesion'
import { formatearFechaHora } from '../utils/formato'
import { AlertaDeError } from '../ui/Estados'
import { Insignia } from '../ui/Insignia'
import { tonoDePrestamo } from '../ui/tonos'

function saludo(): string {
  const hora = new Date().getHours()
  if (hora < 12) return 'Buenos días'
  if (hora < 19) return 'Buenas tardes'
  return 'Buenas noches'
}

const fechaDeHoy = new Intl.DateTimeFormat('es-DO', {
  weekday: 'long',
  day: 'numeric',
  month: 'long',
  year: 'numeric',
}).format(new Date())

export function PaginaInicio() {
  const { usuario } = useSesion()

  const misPrestamos = useQuery({
    queryKey: claves.misPrestamos(),
    queryFn: () => listarMisPrestamos(),
  })
  const notificaciones = useQuery({
    queryKey: claves.notificaciones,
    queryFn: listarNotificaciones,
  })
  const solicitudes = useQuery({
    queryKey: claves.solicitudesMias,
    queryFn: listarSolicitudesMias,
  })
  const recursos = useQuery({
    queryKey: claves.recursos('', true),
    queryFn: () => listarRecursos('', true),
  })

  const prestamos = misPrestamos.data ?? []
  const activos = prestamos.filter((prestamo) => prestamo.estado === 'Activo')
  const porAprobar = prestamos.filter((prestamo) => prestamo.estado === 'Solicitado')
  const sinLeer = notificaciones.data?.filter((notificacion) => !notificacion.leida) ?? []
  const solicitudesPendientes =
    solicitudes.data?.filter((solicitud) => solicitud.estado === 'Pendiente') ?? []
  const recursosDisponibles =
    recursos.data?.reduce((total, recurso) => total + recurso.ejemplaresDisponibles, 0) ?? 0

  const primerNombre = usuario?.nombre.split(/\s+/)[0] ?? ''

  return (
    <div className="space-y-7">
      <section className="relative overflow-hidden rounded-3xl bg-[#16302d] px-6 py-7 text-white shadow-xl sm:px-8 sm:py-9">
        <div
          className="pointer-events-none absolute -right-16 -top-20 size-72 rounded-full border border-white/10"
          aria-hidden
        />
        <div
          className="pointer-events-none absolute -bottom-24 right-16 size-64 rounded-full bg-[#234743]"
          aria-hidden
        />
        <div className="relative flex flex-col gap-6 lg:flex-row lg:items-end lg:justify-between">
          <div>
            <p className="text-[0.68rem] font-bold uppercase tracking-[0.22em] text-[#d9a05b]">
              {fechaDeHoy}
            </p>
            <h1 className="mt-3 font-serif text-3xl leading-tight sm:text-4xl">
              {saludo()}
              {primerNombre ? `, ${primerNombre}` : ''}.
            </h1>
            <p className="mt-2 max-w-xl text-sm leading-6 text-stone-300 sm:text-base">
              Este es el pulso de tu biblioteca: préstamos, permisos y avisos en un mismo
              lugar.
            </p>
          </div>
          <div className="flex flex-wrap gap-2">
            <Link
              to="/catalogo"
              className="inline-flex min-h-10 items-center gap-2 rounded-xl bg-[#d9a05b] px-4 py-2 text-sm font-bold text-[#16302d] transition hover:bg-[#e6b574]"
            >
              <Library className="size-4" />
              Explorar catálogo
            </Link>
            <Link
              to="/mis-prestamos"
              className="inline-flex min-h-10 items-center gap-2 rounded-xl border border-white/20 bg-white/10 px-4 py-2 text-sm font-semibold text-white transition hover:bg-white/15"
            >
              <BookOpen className="size-4" />
              Mis préstamos
            </Link>
          </div>
        </div>
      </section>

      {misPrestamos.isError ? (
        <AlertaDeError error={misPrestamos.error} onReintentar={() => misPrestamos.refetch()} />
      ) : null}

      <section className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {[
          {
            etiqueta: 'Préstamos activos',
            valor: activos.length,
            detalle:
              porAprobar.length > 0
                ? `${porAprobar.length} solicitud(es) esperando aprobación`
                : 'Sin solicitudes en espera',
            icono: BookOpen,
            tono: 'bg-emerald-50 text-emerald-700',
            a: '/mis-prestamos',
          },
          {
            etiqueta: 'Avisos sin leer',
            valor: sinLeer.length,
            detalle: sinLeer.length ? 'Revisa tu bandeja interna' : 'Todo al día',
            icono: Bell,
            tono: 'bg-amber-50 text-amber-700',
            a: '/bandeja',
          },
          {
            etiqueta: 'Permisos pendientes',
            valor: solicitudesPendientes.length,
            detalle: solicitudesPendientes.length
              ? 'Tu solicitud está en revisión'
              : 'Sin trámites pendientes',
            icono: ClipboardList,
            tono: 'bg-sky-50 text-sky-700',
            a: '/mis-permisos',
          },
          {
            etiqueta: 'Ejemplares libres',
            valor: recursosDisponibles,
            detalle: 'Disponibles ahora en el catálogo',
            icono: Sparkles,
            tono: 'bg-violet-50 text-violet-700',
            a: '/catalogo',
          },
        ].map(({ etiqueta, valor, detalle, icono: Icono, tono, a }) => (
          <Link
            key={etiqueta}
            to={a}
            className="tarjeta group flex items-start justify-between gap-4 p-5 transition hover:-translate-y-0.5 hover:border-stone-300"
          >
            <div>
              <p className="etiqueta">{etiqueta}</p>
              <p className="mt-2 font-serif text-4xl leading-none text-[#16302d]">{valor}</p>
              <p className="mt-2 text-xs leading-5 text-stone-500">{detalle}</p>
            </div>
            <span className={`flex size-11 shrink-0 items-center justify-center rounded-2xl ${tono}`}>
              <Icono className="size-5" />
            </span>
          </Link>
        ))}
      </section>

      <div className="grid gap-5 xl:grid-cols-[1.15fr_0.85fr]">
        <section className="tarjeta overflow-hidden">
          <div className="flex items-center justify-between border-b border-stone-100 px-5 py-4">
            <div>
              <p className="etiqueta">Actividad</p>
              <h2 className="font-serif text-xl text-[#16302d]">Tus préstamos recientes</h2>
            </div>
            <Link to="/mis-prestamos" className="inline-flex items-center gap-1 text-sm font-semibold text-[#2d6a62]">
              Ver todos <ArrowRight className="size-4" />
            </Link>
          </div>

          {prestamos.length === 0 ? (
            <div className="px-5 py-10 text-center">
              <BookOpen className="mx-auto size-8 text-stone-300" />
              <p className="mt-3 font-serif text-lg text-stone-700">Aún no tienes préstamos</p>
              <p className="mx-auto mt-1 max-w-sm text-sm leading-6 text-stone-500">
                Busca un título en el catálogo y solicita el ejemplar que quieras llevarte.
              </p>
              <Link
                to="/catalogo"
                className="mt-4 inline-flex min-h-9 items-center gap-2 rounded-lg bg-[#16302d] px-3 py-1.5 text-xs font-semibold text-white transition hover:bg-[#234743]"
              >
                Ir al catálogo
              </Link>
            </div>
          ) : (
            <ul className="divide-y divide-stone-100">
              {prestamos.slice(0, 5).map((prestamo) => (
                <li key={prestamo.id} className="flex items-center gap-4 px-5 py-3.5">
                  <div className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-stone-100 text-stone-500">
                    <BookOpen className="size-4" />
                  </div>
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-semibold text-stone-800">
                      {prestamo.recursoTitulo}
                    </p>
                    <p className="mt-0.5 truncate text-xs text-stone-500">
                      {prestamo.ejemplarCodigo} · solicitado {formatearFechaHora(prestamo.solicitadoEn)}
                    </p>
                  </div>
                  <Insignia tono={tonoDePrestamo(prestamo.estado)}>
                    {ETIQUETAS_ESTADO_PRESTAMO[prestamo.estado]}
                  </Insignia>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="tarjeta overflow-hidden">
          <div className="flex items-center justify-between border-b border-stone-100 px-5 py-4">
            <div>
              <p className="etiqueta">Bandeja</p>
              <h2 className="font-serif text-xl text-[#16302d]">Últimos avisos</h2>
            </div>
            <Link to="/bandeja" className="inline-flex items-center gap-1 text-sm font-semibold text-[#2d6a62]">
              Abrir <ArrowRight className="size-4" />
            </Link>
          </div>

          {notificaciones.data?.length ? (
            <ul className="divide-y divide-stone-100">
              {notificaciones.data.slice(0, 5).map((notificacion) => (
                <li key={notificacion.id} className="flex gap-3 px-5 py-3.5">
                  <span
                    className={`mt-1.5 size-2 shrink-0 rounded-full ${
                      notificacion.leida ? 'bg-stone-300' : 'bg-[#c98745]'
                    }`}
                    aria-hidden
                  />
                  <div className="min-w-0">
                    <p className="text-sm font-semibold leading-5 text-stone-800">
                      {notificacion.titulo}
                    </p>
                    <p className="mt-0.5 line-clamp-2 text-xs leading-5 text-stone-500">
                      {notificacion.cuerpo}
                    </p>
                    <p className="mt-1 text-[0.68rem] text-stone-400">
                      {formatearFechaHora(notificacion.creadaEn)}
                    </p>
                  </div>
                </li>
              ))}
            </ul>
          ) : (
            <div className="px-5 py-10 text-center">
              <Bell className="mx-auto size-8 text-stone-300" />
              <p className="mt-3 font-serif text-lg text-stone-700">Sin avisos por ahora</p>
              <p className="mt-1 text-sm text-stone-500">Te avisaremos cuando algo cambie.</p>
            </div>
          )}
        </section>
      </div>

      {recursos.isError ? (
        <div className="flex items-start gap-3 rounded-2xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900">
          <TriangleAlert className="mt-0.5 size-4 shrink-0" />
          <p>No se pudo consultar el catálogo en este momento. Puedes abrirlo desde el menú.</p>
        </div>
      ) : null}
    </div>
  )
}
