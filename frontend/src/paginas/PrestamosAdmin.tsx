import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { BookOpen, Check, CircleSlash, TriangleAlert } from 'lucide-react'
import { useState } from 'react'
import {
  aprobarPrestamo,
  claves,
  declararPrestamoPerdido,
  listarPrestamos,
  rechazarPrestamo,
} from '../api/servicios'
import {
  ESTADOS_PRESTAMO,
  ETIQUETAS_ESTADO_PRESTAMO,
  type EstadoPrestamo,
  type Prestamo,
} from '../api/tipos'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { AreaTexto, Campo, Selector } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { tonoDePrestamo } from '../ui/tonos'
import { Modal } from '../ui/Modal'
import { formatearFecha, formatearFechaHora, formatearMoneda } from '../utils/formato'

export function PaginaPrestamosAdmin() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const [estado, setEstado] = useState<EstadoPrestamo | ''>('Solicitado')
  const [rechazo, setRechazo] = useState<Prestamo | null>(null)
  const [perdida, setPerdida] = useState<Prestamo | null>(null)
  const [motivo, setMotivo] = useState('')

  const prestamos = useQuery({
    queryKey: claves.prestamos(estado || undefined),
    queryFn: () => listarPrestamos(estado || undefined),
  })

  const invalidar = async () => {
    await Promise.all([
      clienteDeConsultas.invalidateQueries({ queryKey: ['prestamos'] }),
      clienteDeConsultas.invalidateQueries({ queryKey: ['catalogo'] }),
      clienteDeConsultas.invalidateQueries({ queryKey: claves.notificaciones }),
    ])
  }

  const aprobacion = useMutation({
    mutationFn: (id: string) => aprobarPrestamo(id),
    onSuccess: async () => {
      mostrar('Préstamo aprobado y ejemplar entregado.', 'exito')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const rechazoMutacion = useMutation({
    mutationFn: ({ id, motivo }: { id: string; motivo: string }) =>
      rechazarPrestamo(id, motivo),
    onSuccess: async () => {
      mostrar('Solicitud rechazada y socio notificado.', 'exito')
      setRechazo(null)
      setMotivo('')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const perdidaMutacion = useMutation({
    mutationFn: ({ id, motivo }: { id: string; motivo: string }) =>
      declararPrestamoPerdido(id, motivo),
    onSuccess: async () => {
      mostrar('Pérdida declarada y multa calculada.', 'exito')
      setPerdida(null)
      setMotivo('')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const abrirRechazo = (prestamo: Prestamo) => {
    setMotivo('')
    setRechazo(prestamo)
  }

  const abrirPerdida = (prestamo: Prestamo) => {
    setMotivo('')
    setPerdida(prestamo)
  }

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Administración"
        titulo="Préstamos"
        descripcion="Aprueba solicitudes, rechaza las que no cumplen y declara pérdidas con su multa."
      />

      <div className="tarjeta flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3">
          <span className="etiqueta">Estado</span>
          <Selector
            value={estado}
            onChange={(evento) => setEstado(evento.target.value as EstadoPrestamo | '')}
            className="min-w-44"
            aria-label="Filtrar préstamos por estado"
          >
            <option value="">Todos</option>
            {ESTADOS_PRESTAMO.map((valor) => (
              <option key={valor} value={valor}>
                {ETIQUETAS_ESTADO_PRESTAMO[valor]}
              </option>
            ))}
          </Selector>
        </div>
        <p className="text-xs text-stone-500">
          {prestamos.data?.length ?? 0} préstamo(s) en esta vista
        </p>
      </div>

      {prestamos.isError ? (
        <AlertaDeError error={prestamos.error} onReintentar={() => prestamos.refetch()} />
      ) : prestamos.isPending ? (
        <Cargando mensaje="Cargando préstamos…" />
      ) : prestamos.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="No hay préstamos en esta vista"
            descripcion="Cuando un socio solicite un ejemplar, aparecerá aquí para su revisión."
            icono={<BookOpen className="size-7" />}
          />
        </div>
      ) : (
        <div className="tarjeta overflow-hidden">
          <div className="overflow-x-auto">
            <table className="tabla-biblioteca min-w-[900px]">
              <thead>
                <tr>
                  <th>Socio</th>
                  <th>Título / ejemplar</th>
                  <th>Estado</th>
                  <th>Solicitado</th>
                  <th>Límite</th>
                  <th>Multa</th>
                  <th className="text-right">Acciones</th>
                </tr>
              </thead>
              <tbody>
                {prestamos.data.map((prestamo) => (
                  <tr key={prestamo.id}>
                    <td>
                      <p className="font-mono text-xs font-semibold text-stone-700">
                        {prestamo.numeroSocio}
                      </p>
                      <p className="mt-0.5 font-mono text-[0.65rem] text-stone-400">
                        {prestamo.socioId.slice(0, 8)}…
                      </p>
                    </td>
                    <td>
                      <p className="font-semibold text-stone-800">{prestamo.recursoTitulo}</p>
                      <p className="mt-0.5 text-xs text-stone-500">
                        Ejemplar {prestamo.ejemplarCodigo}
                      </p>
                      {prestamo.motivo ? (
                        <p className="mt-1 max-w-xs text-xs leading-5 text-stone-500">
                          Motivo: {prestamo.motivo}
                        </p>
                      ) : null}
                    </td>
                    <td>
                      <Insignia tono={tonoDePrestamo(prestamo.estado)} punto>
                        {ETIQUETAS_ESTADO_PRESTAMO[prestamo.estado]}
                      </Insignia>
                    </td>
                    <td className="whitespace-nowrap text-xs">
                      {formatearFechaHora(prestamo.solicitadoEn)}
                    </td>
                    <td className="whitespace-nowrap text-xs">{formatearFecha(prestamo.fechaLimite)}</td>
                    <td className="whitespace-nowrap text-xs">
                      {prestamo.estado === 'Perdido' ? (
                        <span className="font-semibold text-red-700">
                          {formatearMoneda(prestamo.multaDop, 'DOP')}
                          <span className="block font-normal text-stone-400">
                            {formatearMoneda(prestamo.multaUsd, 'USD')}
                          </span>
                        </span>
                      ) : (
                        '—'
                      )}
                    </td>
                    <td>
                      <div className="flex justify-end gap-2">
                        {prestamo.estado === 'Solicitado' ? (
                          <>
                            <Boton
                              tamano="sm"
                              cargando={
                                aprobacion.isPending && aprobacion.variables === prestamo.id
                              }
                              onClick={() => aprobacion.mutate(prestamo.id)}
                              icono={<Check className="size-3.5" />}
                            >
                              Aprobar
                            </Boton>
                            <Boton
                              variante="secundario"
                              tamano="sm"
                              onClick={() => abrirRechazo(prestamo)}
                              icono={<CircleSlash className="size-3.5" />}
                            >
                              Rechazar
                            </Boton>
                          </>
                        ) : prestamo.estado === 'Activo' ? (
                          <Boton
                            variante="ambar"
                            tamano="sm"
                            onClick={() => abrirPerdida(prestamo)}
                            icono={<TriangleAlert className="size-3.5" />}
                          >
                            Declarar perdido
                          </Boton>
                        ) : (
                          <span className="text-xs text-stone-400">Sin acciones</span>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="border-t border-stone-100 px-4 py-3 text-xs leading-5 text-stone-500">
            La devolución sólo la registra el socio titular. El administrador aprueba, rechaza o
            declara la pérdida; la multa se calcula con la API de tasa de cambio.
          </div>
        </div>
      )}

      <Modal
        abierto={Boolean(rechazo)}
        onCerrar={() => setRechazo(null)}
        titulo="Rechazar solicitud"
        descripcion={
          rechazo
            ? `${rechazo.recursoTitulo} · ${rechazo.numeroSocio}`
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
            rechazoMutacion.mutate({ id: rechazo.id, motivo: motivo.trim() })
          }}
        >
          <Campo
            etiqueta="Motivo del rechazo"
            htmlFor="motivo-rechazo"
            ayuda="El socio verá este motivo en su notificación."
            requerido
          >
            <AreaTexto
              id="motivo-rechazo"
              value={motivo}
              onChange={(evento) => setMotivo(evento.target.value)}
              placeholder="Explica por qué no se puede aprobar la solicitud…"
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
              Rechazar solicitud
            </Boton>
          </div>
        </form>
      </Modal>

      <Modal
        abierto={Boolean(perdida)}
        onCerrar={() => setPerdida(null)}
        titulo="Declarar préstamo perdido"
        descripcion={
          perdida
            ? `${perdida.recursoTitulo} · ${perdida.numeroSocio}`
            : undefined
        }
      >
        <form
          className="space-y-4"
          onSubmit={(evento) => {
            evento.preventDefault()
            if (!perdida) return
            if (!motivo.trim()) {
              mostrar('Escribe el motivo de la pérdida.', 'error')
              return
            }
            perdidaMutacion.mutate({ id: perdida.id, motivo: motivo.trim() })
          }}
        >
          <div className="flex items-start gap-3 rounded-2xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm leading-6 text-amber-900">
            <TriangleAlert className="mt-0.5 size-4 shrink-0" />
            <p>
              La multa se calcula con el costo de reposición y la tasa de cambio vigente. Esta
              acción cierra el préstamo y notifica al socio.
            </p>
          </div>
          <Campo
            etiqueta="Motivo de la pérdida"
            htmlFor="motivo-perdida"
            ayuda="Quedará en el historial y en la notificación del socio."
            requerido
          >
            <AreaTexto
              id="motivo-perdida"
              value={motivo}
              onChange={(evento) => setMotivo(evento.target.value)}
              placeholder="Describe lo ocurrido…"
              maxLength={500}
            />
          </Campo>
          <div className="flex justify-end gap-2">
            <Boton variante="fantasma" onClick={() => setPerdida(null)}>
              Cancelar
            </Boton>
            <Boton
              type="submit"
              variante="ambar"
              cargando={perdidaMutacion.isPending}
              icono={<TriangleAlert className="size-4" />}
            >
              Declarar perdido
            </Boton>
          </div>
        </form>
      </Modal>
    </div>
  )
}
