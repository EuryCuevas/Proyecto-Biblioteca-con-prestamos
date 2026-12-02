import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ClipboardList, Plus, ShieldCheck } from 'lucide-react'
import { useState } from 'react'
import {
  claves,
  crearSolicitud,
  listarSolicitudesMias,
} from '../api/servicios'
import {
  ETIQUETAS_ESTADO_SOLICITUD,
} from '../api/tipos'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { Campo, Selector } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { tonoDeSolicitud } from '../ui/tonos'
import { describirOperacion, formatearFechaHora } from '../utils/formato'

export function PaginaSolicitudes() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const [operacion, setOperacion] = useState('prestamos.especial')

  const solicitudes = useQuery({
    queryKey: claves.solicitudesMias,
    queryFn: listarSolicitudesMias,
  })

  const creacion = useMutation({
    mutationFn: () => crearSolicitud(operacion),
    onSuccess: async () => {
      mostrar('Solicitud enviada. Un administrador la revisará.', 'exito')
      await clienteDeConsultas.invalidateQueries({ queryKey: claves.solicitudesMias })
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Permisos"
        titulo="Mis solicitudes de permiso"
        descripcion="Pide acceso a operaciones especiales y sigue el estado de cada solicitud."
      />

      <div className="grid gap-5 lg:grid-cols-[0.9fr_1.1fr]">
        <section className="tarjeta p-5">
          <div className="flex items-start gap-3">
            <span className="flex size-11 shrink-0 items-center justify-center rounded-2xl bg-amber-50 text-amber-700">
              <ShieldCheck className="size-5" />
            </span>
            <div>
              <h2 className="font-serif text-xl text-[#16302d]">Nueva solicitud</h2>
              <p className="mt-1 text-sm leading-6 text-stone-600">
                El permiso de préstamo especial se aplica cuando un administrador aprueba la
                solicitud.
              </p>
            </div>
          </div>

          <form
            className="mt-5 space-y-4"
            onSubmit={(evento) => {
              evento.preventDefault()
              creacion.mutate()
            }}
          >
            <Campo
              etiqueta="Operación solicitada"
              htmlFor="operacion"
              ayuda="La solicitud se envía con la clave de la operación. El administrador la revisa antes de aplicarla."
              requerido
            >
              <Selector
                id="operacion"
                value={operacion}
                onChange={(evento) => setOperacion(evento.target.value)}
              >
                <option value="prestamos.especial">Préstamo especial</option>
              </Selector>
            </Campo>

            <Boton
              type="submit"
              bloque
              cargando={creacion.isPending}
              icono={<Plus className="size-4" />}
            >
              Enviar solicitud
            </Boton>
          </form>
        </section>

        <section className="tarjeta overflow-hidden">
          <div className="border-b border-stone-100 px-5 py-4">
            <p className="etiqueta">Historial</p>
            <h2 className="font-serif text-xl text-[#16302d]">Tus solicitudes</h2>
          </div>

          {solicitudes.isError ? (
            <div className="p-4">
              <AlertaDeError
                error={solicitudes.error}
                onReintentar={() => solicitudes.refetch()}
              />
            </div>
          ) : solicitudes.isPending ? (
            <Cargando mensaje="Cargando solicitudes…" />
          ) : solicitudes.data.length === 0 ? (
            <EstadoVacio
              titulo="Sin solicitudes todavía"
              descripcion="Cuando envíes una, aparecerá aquí con su estado y el motivo si es rechazada."
              icono={<ClipboardList className="size-7" />}
            />
          ) : (
            <ul className="divide-y divide-stone-100">
              {solicitudes.data.map((solicitud) => (
                <li key={solicitud.id} className="px-5 py-4">
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                      <p className="font-semibold text-stone-800">
                        {describirOperacion(solicitud.operacion)}
                      </p>
                      <p className="mt-0.5 font-mono text-[0.68rem] text-stone-400">
                        {solicitud.operacion}
                      </p>
                    </div>
                    <Insignia tono={tonoDeSolicitud(solicitud.estado)} punto>
                      {ETIQUETAS_ESTADO_SOLICITUD[solicitud.estado]}
                    </Insignia>
                  </div>
                  <p className="mt-2 text-xs text-stone-500">
                    Creada el {formatearFechaHora(solicitud.creadaEn)}
                    {solicitud.aprobadaEn
                      ? ` · aprobada el ${formatearFechaHora(solicitud.aprobadaEn)}`
                      : ''}
                    {solicitud.rechazadaEn
                      ? ` · rechazada el ${formatearFechaHora(solicitud.rechazadaEn)}`
                      : ''}
                  </p>
                  {solicitud.motivoRechazo ? (
                    <p className="mt-2 rounded-xl border border-red-100 bg-red-50 px-3 py-2 text-xs leading-5 text-red-700">
                      {solicitud.motivoRechazo}
                    </p>
                  ) : null}
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  )
}
