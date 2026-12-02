import { useQuery } from '@tanstack/react-query'
import { BarChart3, CalendarDays, Info, TrendingUp } from 'lucide-react'
import { useState } from 'react'
import {
  claves,
  puntualidadPorEditorial,
  solicitudesPorEstado,
} from '../api/servicios'
import {
  ETIQUETAS_ESTADO_SOLICITUD,
  type EstadoSolicitud,
} from '../api/tipos'
import { useSesion } from '../sesion/useSesion'
import { Boton } from '../ui/Boton'
import { Campo, Entrada } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { tonoDeSolicitud } from '../ui/tonos'
import { fechaLocalParaInput, sumarDias } from '../utils/formato'

const colores: Record<EstadoSolicitud, string> = {
  Pendiente: 'bg-amber-400',
  Aprobada: 'bg-emerald-500',
  Aplicada: 'bg-teal-600',
  Rechazada: 'bg-red-400',
}

export function PaginaReportes() {
  const { usuario } = useSesion()
  const [desde, setDesde] = useState(() =>
    fechaLocalParaInput(sumarDias(new Date(), -30)),
  )
  const [hasta, setHasta] = useState(() => fechaLocalParaInput())

  const rangoValido = desde <= hasta

  const solicitudes = useQuery({
    queryKey: claves.reporteSolicitudes(desde, hasta),
    queryFn: () => solicitudesPorEstado(desde, hasta),
    enabled: rangoValido,
  })

  const puntualidad = useQuery({
    queryKey: claves.reportePuntualidad(desde, hasta),
    queryFn: () => puntualidadPorEditorial(desde, hasta),
    enabled: rangoValido,
  })

  const totalSolicitudes =
    solicitudes.data?.reduce((total, fila) => total + fila.total, 0) ?? 0
  const maximoSolicitudes = Math.max(
    ...(solicitudes.data?.map((fila) => fila.total) ?? [1]),
    1,
  )

  const restablecerRango = () => {
    setDesde(fechaLocalParaInput(sumarDias(new Date(), -30)))
    setHasta(fechaLocalParaInput())
  }

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Analítica"
        titulo="Reportes"
        descripcion="Consultas agregadas de solicitudes de permiso y puntualidad de devoluciones. El ámbito depende de tu rol."
      />

      <section className="tarjeta flex flex-col gap-4 p-4 lg:flex-row lg:items-end lg:justify-between">
        <div className="grid flex-1 gap-3 sm:grid-cols-[1fr_1fr_auto] sm:items-end">
          <Campo etiqueta="Desde" htmlFor="desde">
            <Entrada
              id="desde"
              type="date"
              value={desde}
              onChange={(evento) => setDesde(evento.target.value)}
            />
          </Campo>
          <Campo etiqueta="Hasta" htmlFor="hasta">
            <Entrada
              id="hasta"
              type="date"
              value={hasta}
              onChange={(evento) => setHasta(evento.target.value)}
            />
          </Campo>
          <Boton
            variante="secundario"
            onClick={restablecerRango}
            icono={<CalendarDays className="size-4" />}
          >
            Últimos 30 días
          </Boton>
        </div>
        <div className="flex items-start gap-2 rounded-xl bg-stone-100 px-3 py-2 text-xs leading-5 text-stone-600">
          <Info className="mt-0.5 size-4 shrink-0" />
          <p>
            {usuario?.rol === 'Administrador'
              ? 'Como administrador ves todos los registros.'
              : 'Como socio estándar sólo ves tus propios registros.'}
          </p>
        </div>
      </section>

      {!rangoValido ? (
        <div className="rounded-2xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-700">
          La fecha “desde” no puede ser posterior a la fecha “hasta”.
        </div>
      ) : (
        <div className="grid gap-5 xl:grid-cols-2">
          <section className="tarjeta overflow-hidden">
            <div className="flex items-start justify-between gap-3 border-b border-stone-100 px-5 py-4">
              <div>
                <p className="etiqueta">Permisos</p>
                <h2 className="font-serif text-xl text-[#16302d]">Solicitudes por estado</h2>
              </div>
              <span className="rounded-xl bg-[#16302d] px-3 py-1.5 text-sm font-bold text-white">
                {totalSolicitudes}
              </span>
            </div>

            {solicitudes.isError ? (
              <div className="p-4">
                <AlertaDeError
                  error={solicitudes.error}
                  onReintentar={() => solicitudes.refetch()}
                />
              </div>
            ) : solicitudes.isPending ? (
              <Cargando mensaje="Calculando solicitudes…" />
            ) : solicitudes.data.length === 0 ? (
              <EstadoVacio
                titulo="Sin solicitudes en el período"
                descripcion="Prueba con un rango de fechas más amplio."
                icono={<BarChart3 className="size-7" />}
              />
            ) : (
              <div className="space-y-4 p-5">
                {solicitudes.data.map((fila) => (
                  <div key={fila.estado}>
                    <div className="flex items-center justify-between gap-3">
                      <Insignia tono={tonoDeSolicitud(fila.estado)}>
                        {ETIQUETAS_ESTADO_SOLICITUD[fila.estado]}
                      </Insignia>
                      <span className="text-sm font-bold text-stone-700">{fila.total}</span>
                    </div>
                    <div className="mt-2 h-2.5 overflow-hidden rounded-full bg-stone-100">
                      <div
                        className={`h-full rounded-full ${colores[fila.estado]}`}
                        style={{ width: `${(fila.total / maximoSolicitudes) * 100}%` }}
                      />
                    </div>
                  </div>
                ))}
              </div>
            )}
          </section>

          <section className="tarjeta overflow-hidden">
            <div className="flex items-start justify-between gap-3 border-b border-stone-100 px-5 py-4">
              <div>
                <p className="etiqueta">Devoluciones</p>
                <h2 className="font-serif text-xl text-[#16302d]">Puntualidad por editorial</h2>
              </div>
              <TrendingUp className="size-5 text-[#2d6a62]" />
            </div>

            {puntualidad.isError ? (
              <div className="p-4">
                <AlertaDeError
                  error={puntualidad.error}
                  onReintentar={() => puntualidad.refetch()}
                />
              </div>
            ) : puntualidad.isPending ? (
              <Cargando mensaje="Calculando puntualidad…" />
            ) : puntualidad.data.length === 0 ? (
              <EstadoVacio
                titulo="Sin devoluciones en el período"
                descripcion="El reporte cuenta sólo préstamos devueltos dentro del rango."
                icono={<BarChart3 className="size-7" />}
              />
            ) : (
              <ul className="divide-y divide-stone-100">
                {puntualidad.data.map((fila) => (
                  <li key={fila.editorial} className="px-5 py-4">
                    <div className="flex items-baseline justify-between gap-3">
                      <p className="font-semibold text-stone-800">{fila.editorial}</p>
                      <p className="font-serif text-xl text-[#16302d]">
                        {fila.porcentajeATiempo.toFixed(1)}%
                      </p>
                    </div>
                    <p className="mt-0.5 text-xs text-stone-500">
                      {fila.aTiempo} de {fila.total} devueltos a tiempo
                    </p>
                    <div className="mt-2 h-2 overflow-hidden rounded-full bg-stone-100">
                      <div
                        className="h-full rounded-full bg-[#2d6a62]"
                        style={{ width: `${Math.min(fila.porcentajeATiempo, 100)}%` }}
                      />
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}
    </div>
  )
}
