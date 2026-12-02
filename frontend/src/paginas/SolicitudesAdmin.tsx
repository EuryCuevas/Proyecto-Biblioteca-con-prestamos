import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Check, CircleSlash, ListChecks } from 'lucide-react'
import { useState } from 'react'
import {
  aprobarSolicitud,
  claves,
  listarSolicitudesPendientes,
  listarUsuarios,
  rechazarSolicitud,
} from '../api/servicios'
import type { SolicitudDePermiso } from '../api/tipos'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { AreaTexto, Campo } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { Modal } from '../ui/Modal'
import { acortarId, describirOperacion, formatearFechaHora } from '../utils/formato'

export function PaginaSolicitudesAdmin() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const [rechazo, setRechazo] = useState<SolicitudDePermiso | null>(null)
  const [motivo, setMotivo] = useState('')

  const solicitudes = useQuery({
    queryKey: claves.solicitudesPendientes,
    queryFn: listarSolicitudesPendientes,
  })

  const usuarios = useQuery({
    queryKey: claves.usuarios,
    queryFn: listarUsuarios,
  })

  const usuariosPorId = new Map(
    (usuarios.data ?? []).map((usuario) => [usuario.id, usuario]),
  )

  const invalidar = async () => {
    await Promise.all([
      clienteDeConsultas.invalidateQueries({ queryKey: ['solicitudes'] }),
      clienteDeConsultas.invalidateQueries({ queryKey: claves.notificaciones }),
      clienteDeConsultas.invalidateQueries({ queryKey: claves.usuarios }),
    ])
  }

  const aprobacion = useMutation({
    mutationFn: (solicitudId: string) => aprobarSolicitud(solicitudId),
    onSuccess: async () => {
      mostrar('Solicitud aprobada. El permiso ya está aplicado.', 'exito')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const rechazoMutacion = useMutation({
    mutationFn: ({ solicitudId, motivo }: { solicitudId: string; motivo: string }) =>
      rechazarSolicitud(solicitudId, motivo),
    onSuccess: async () => {
      mostrar('Solicitud rechazada y solicitante notificado.', 'exito')
      setRechazo(null)
      setMotivo('')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Administración"
        titulo="Solicitudes de permiso"
        descripcion="Revisa las solicitudes pendientes de los socios, apruébalas o recházalas con un motivo."
      />

      {solicitudes.isError ? (
        <AlertaDeError error={solicitudes.error} onReintentar={() => solicitudes.refetch()} />
      ) : solicitudes.isPending ? (
        <Cargando mensaje="Cargando solicitudes pendientes…" />
      ) : solicitudes.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="No hay solicitudes pendientes"
            descripcion="Cuando un socio pida un permiso, aparecerá aquí para su revisión."
            icono={<ListChecks className="size-7" />}
          />
        </div>
      ) : (
        <div className="grid gap-4 xl:grid-cols-2">
          {solicitudes.data.map((solicitud) => {
            const usuario = usuariosPorId.get(solicitud.solicitanteId)

            return (
              <article key={solicitud.id} className="tarjeta p-5">
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <p className="font-serif text-xl leading-tight text-[#16302d]">
                      {describirOperacion(solicitud.operacion)}
                    </p>
                    <p className="mt-0.5 font-mono text-[0.68rem] text-stone-400">
                      {solicitud.operacion}
                    </p>
                  </div>
                  <Insignia tono="ambar" punto>
                    Pendiente
                  </Insignia>
                </div>

                <dl className="mt-4 grid gap-2 text-sm sm:grid-cols-2">
                  <div className="rounded-xl bg-white px-3 py-2">
                    <dt className="etiqueta">Solicitante</dt>
                    <dd className="mt-1 font-semibold text-stone-800">
                      {usuario?.nombre ?? acortarId(solicitud.solicitanteId)}
                    </dd>
                    {usuario ? (
                      <dd className="text-xs text-stone-500">{usuario.correo}</dd>
                    ) : null}
                  </div>
                  <div className="rounded-xl bg-white px-3 py-2">
                    <dt className="etiqueta">Creada</dt>
                    <dd className="mt-1 text-stone-700">
                      {formatearFechaHora(solicitud.creadaEn)}
                    </dd>
                  </div>
                </dl>

                <div className="mt-4 flex justify-end gap-2">
                  <Boton
                    variante="secundario"
                    tamano="sm"
                    onClick={() => {
                      setMotivo('')
                      setRechazo(solicitud)
                    }}
                    icono={<CircleSlash className="size-3.5" />}
                  >
                    Rechazar
                  </Boton>
                  <Boton
                    tamano="sm"
                    cargando={
                      aprobacion.isPending && aprobacion.variables === solicitud.id
                    }
                    onClick={() => aprobacion.mutate(solicitud.id)}
                    icono={<Check className="size-3.5" />}
                  >
                    Aprobar permiso
                  </Boton>
                </div>
              </article>
            )
          })}
        </div>
      )}

      <Modal
        abierto={Boolean(rechazo)}
        onCerrar={() => setRechazo(null)}
        titulo="Rechazar solicitud de permiso"
        descripcion={
          rechazo
            ? `${describirOperacion(rechazo.operacion)} · ${acortarId(rechazo.solicitanteId)}`
            : undefined
        }
      >
        <form
          className="space-y-4"
          onSubmit={(evento) => {
            evento.preventDefault()
            if (!rechazo) return
            if (!motivo.trim()) {
              mostrar('Escribe el motivo del rechazo.', 'error')
              return
            }
            rechazoMutacion.mutate({
              solicitudId: rechazo.id,
              motivo: motivo.trim(),
            })
          }}
        >
          <Campo
            etiqueta="Motivo del rechazo"
            htmlFor="motivo-solicitud"
            ayuda="El socio verá este motivo en su historial y en su bandeja."
            requerido
          >
            <AreaTexto
              id="motivo-solicitud"
              value={motivo}
              onChange={(evento) => setMotivo(evento.target.value)}
              placeholder="Explica por qué no se concede el permiso…"
              maxLength={500}
            />
          </Campo>
          <div className="flex justify-end gap-2">
            <Boton variante="fantasma" onClick={() => setRechazo(null)}>
              Cancelar
            </Boton>
            <Boton
              type="submit"
              variante="peligro"
              cargando={rechazoMutacion.isPending}
              icono={<CircleSlash className="size-4" />}
            >
              Rechazar permiso
            </Boton>
          </div>
        </form>
      </Modal>
    </div>
  )
}
