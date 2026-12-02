import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Bell, Check, Mail, MailX, Inbox } from 'lucide-react'
import { useState } from 'react'
import {
  activarCorreoDeNotificaciones,
  claves,
  desactivarCorreoDeNotificaciones,
  listarNotificaciones,
  marcarNotificacionLeida,
} from '../api/servicios'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { cn } from '../ui/cn'
import { formatearFechaHora } from '../utils/formato'

type Filtro = 'todas' | 'sin-leer'

export function PaginaNotificaciones() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const [filtro, setFiltro] = useState<Filtro>('todas')

  const notificaciones = useQuery({
    queryKey: claves.notificaciones,
    queryFn: listarNotificaciones,
  })

  const invalidar = () =>
    clienteDeConsultas.invalidateQueries({ queryKey: claves.notificaciones })

  const marcarLeida = useMutation({
    mutationFn: (id: string) => marcarNotificacionLeida(id),
    onSuccess: invalidar,
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const correo = useMutation({
    mutationFn: (activar: boolean) =>
      activar ? activarCorreoDeNotificaciones() : desactivarCorreoDeNotificaciones(),
    onSuccess: async (_, activar) => {
      mostrar(
        activar
          ? 'Canal de correo activado. Volverás a recibir avisos por correo.'
          : 'Canal de correo desactivado. Tu bandeja interna sigue funcionando.',
        'exito',
      )
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const datos = notificaciones.data ?? []
  const sinLeer = datos.filter((notificacion) => !notificacion.leida)
  const visibles = filtro === 'sin-leer' ? sinLeer : datos

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Bandeja"
        titulo="Notificaciones"
        descripcion="Los avisos de préstamos, permisos y cuentas llegan aquí. La bandeja interna nunca se desactiva."
        acciones={
          <div className="flex flex-wrap gap-2">
            <Boton
              variante="secundario"
              tamano="sm"
              cargando={correo.isPending && correo.variables === true}
              onClick={() => correo.mutate(true)}
              icono={<Mail className="size-3.5" />}
            >
              Activar correo
            </Boton>
            <Boton
              variante="secundario"
              tamano="sm"
              cargando={correo.isPending && correo.variables === false}
              onClick={() => correo.mutate(false)}
              icono={<MailX className="size-3.5" />}
            >
              Desactivar correo
            </Boton>
          </div>
        }
      />

      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="inline-flex rounded-xl border border-stone-300 bg-white p-1 shadow-sm">
          {(
            [
              ['todas', 'Todas'],
              ['sin-leer', `Sin leer${sinLeer.length ? ` (${sinLeer.length})` : ''}`],
            ] as const
          ).map(([valor, etiqueta]) => (
            <button
              key={valor}
              type="button"
              onClick={() => setFiltro(valor)}
              className={cn(
                'rounded-lg px-3 py-1.5 text-xs font-semibold transition',
                filtro === valor
                  ? 'bg-[#16302d] text-white'
                  : 'text-stone-600 hover:bg-stone-100',
              )}
            >
              {etiqueta}
            </button>
          ))}
        </div>
        <p className="text-xs text-stone-500">
          {sinLeer.length} sin leer de {datos.length}
        </p>
      </div>

      {notificaciones.isError ? (
        <AlertaDeError
          error={notificaciones.error}
          onReintentar={() => notificaciones.refetch()}
        />
      ) : notificaciones.isPending ? (
        <Cargando mensaje="Cargando tu bandeja…" />
      ) : visibles.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo={filtro === 'sin-leer' ? 'No tienes avisos sin leer' : 'Tu bandeja está vacía'}
            descripcion={
              filtro === 'sin-leer'
                ? 'Cuando llegue un aviso nuevo aparecerá aquí.'
                : 'Las notificaciones de préstamos y permisos aparecerán en esta pantalla.'
            }
            icono={<Inbox className="size-7" />}
          />
        </div>
      ) : (
        <ul className="space-y-3">
          {visibles.map((notificacion) => (
            <li
              key={notificacion.id}
              className={cn(
                'tarjeta flex gap-4 p-4 sm:p-5',
                !notificacion.leida && 'border-[#d9a05b]/50 bg-[#fffaf0]',
              )}
            >
              <span
                className={cn(
                  'mt-0.5 flex size-10 shrink-0 items-center justify-center rounded-2xl',
                  notificacion.leida
                    ? 'bg-stone-100 text-stone-400'
                    : 'bg-amber-100 text-amber-700',
                )}
              >
                <Bell className="size-4" />
              </span>
              <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-start justify-between gap-2">
                  <div>
                    <p className="font-semibold text-stone-800">{notificacion.titulo}</p>
                    <p className="mt-0.5 font-mono text-[0.65rem] uppercase tracking-wide text-stone-400">
                      {notificacion.tipo}
                    </p>
                  </div>
                  <Insignia tono={notificacion.leida ? 'neutro' : 'ambar'} punto>
                    {notificacion.leida ? 'Leída' : 'Nueva'}
                  </Insignia>
                </div>
                <p className="mt-2 text-sm leading-6 text-stone-600">{notificacion.cuerpo}</p>
                <div className="mt-3 flex flex-wrap items-center gap-3 text-xs text-stone-400">
                  <span>{formatearFechaHora(notificacion.creadaEn)}</span>
                  {notificacion.leidaEn ? (
                    <span>Leída {formatearFechaHora(notificacion.leidaEn)}</span>
                  ) : null}
                  {!notificacion.leida ? (
                    <Boton
                      variante="fantasma"
                      tamano="sm"
                      cargando={
                        marcarLeida.isPending && marcarLeida.variables === notificacion.id
                      }
                      onClick={() => marcarLeida.mutate(notificacion.id)}
                      icono={<Check className="size-3.5" />}
                    >
                      Marcar como leída
                    </Boton>
                  ) : null}
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
