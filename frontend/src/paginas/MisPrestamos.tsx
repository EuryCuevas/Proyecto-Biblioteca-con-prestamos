import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { BookOpen, RotateCcw, Search } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import {
  claves,
  devolverPrestamo,
  listarMisPrestamos,
} from '../api/servicios'
import {
  ESTADOS_PRESTAMO,
  ETIQUETAS_ESTADO_PRESTAMO,
  type EstadoPrestamo,
} from '../api/tipos'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { Selector } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { tonoDePrestamo } from '../ui/tonos'
import { formatearFecha, formatearMoneda } from '../utils/formato'

export function PaginaMisPrestamos() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const [estado, setEstado] = useState<EstadoPrestamo | ''>('')

  const prestamos = useQuery({
    queryKey: claves.misPrestamos(estado || undefined),
    queryFn: () => listarMisPrestamos(estado || undefined),
  })

  const devolucion = useMutation({
    mutationFn: (id: string) => devolverPrestamo(id),
    onSuccess: async () => {
      mostrar('Devolución registrada. ¡Gracias por devolver a tiempo!', 'exito')
      await Promise.all([
        clienteDeConsultas.invalidateQueries({ queryKey: ['prestamos'] }),
        clienteDeConsultas.invalidateQueries({ queryKey: ['catalogo'] }),
        clienteDeConsultas.invalidateQueries({ queryKey: claves.notificaciones }),
      ])
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const confirmarDevolucion = (id: string, titulo: string) => {
    if (
      window.confirm(
        `¿Registrar la devolución de “${titulo}”? Esta acción no se puede deshacer.`,
      )
    ) {
      devolucion.mutate(id)
    }
  }

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Circulación"
        titulo="Mis préstamos"
        descripcion="Sigue el estado de tus solicitudes, las fechas límite y las devoluciones."
        acciones={
          <Link
            to="/catalogo"
            className="inline-flex min-h-10 items-center gap-2 rounded-xl bg-[#16302d] px-4 py-2 text-sm font-semibold text-white transition hover:bg-[#234743]"
          >
            <Search className="size-4" />
            Solicitar un préstamo
          </Link>
        }
      />

      <div className="tarjeta flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3">
          <span className="etiqueta">Filtrar por estado</span>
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
        <Cargando mensaje="Cargando tus préstamos…" />
      ) : prestamos.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo={estado ? 'No hay préstamos con ese estado' : 'Todavía no tienes préstamos'}
            descripcion={
              estado
                ? 'Cambia el filtro para ver otras solicitudes.'
                : 'Encuentra un título en el catálogo y solicita un ejemplar.'
            }
            icono={<BookOpen className="size-7" />}
            accion={
              <Link
                to="/catalogo"
                className="inline-flex min-h-10 items-center gap-2 rounded-xl bg-[#16302d] px-4 py-2 text-sm font-semibold text-white transition hover:bg-[#234743]"
              >
                Explorar catálogo
              </Link>
            }
          />
        </div>
      ) : (
        <div className="tarjeta overflow-hidden">
          <div className="overflow-x-auto">
            <table className="tabla-biblioteca min-w-[720px]">
              <thead>
                <tr>
                  <th>Título</th>
                  <th>Ejemplar</th>
                  <th>Estado</th>
                  <th>Solicitado</th>
                  <th>Fecha límite</th>
                  <th>Multa</th>
                  <th className="text-right">Acción</th>
                </tr>
              </thead>
              <tbody>
                {prestamos.data.map((prestamo) => (
                  <tr key={prestamo.id}>
                    <td>
                      <p className="font-semibold text-stone-800">{prestamo.recursoTitulo}</p>
                      {prestamo.motivo ? (
                        <p className="mt-0.5 max-w-xs text-xs leading-5 text-stone-500">
                          {prestamo.motivo}
                        </p>
                      ) : null}
                    </td>
                    <td className="font-mono text-xs text-stone-600">{prestamo.ejemplarCodigo}</td>
                    <td>
                      <Insignia tono={tonoDePrestamo(prestamo.estado)} punto>
                        {ETIQUETAS_ESTADO_PRESTAMO[prestamo.estado]}
                      </Insignia>
                    </td>
                    <td className="whitespace-nowrap text-xs">{formatearFecha(prestamo.solicitadoEn)}</td>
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
                    <td className="text-right">
                      {prestamo.estado === 'Activo' ? (
                        <Boton
                          variante="secundario"
                          tamano="sm"
                          cargando={
                            devolucion.isPending && devolucion.variables === prestamo.id
                          }
                          onClick={() =>
                            confirmarDevolucion(prestamo.id, prestamo.recursoTitulo)
                          }
                          icono={<RotateCcw className="size-3.5" />}
                        >
                          Devolver
                        </Boton>
                      ) : (
                        <span className="text-xs text-stone-400">—</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="border-t border-stone-100 px-4 py-3 text-xs leading-5 text-stone-500">
            Sólo el socio titular puede registrar la devolución de su préstamo. Las multas se
            calculan con la tasa de cambio del día en que se declara la pérdida.
          </div>
        </div>
      )}
    </div>
  )
}
