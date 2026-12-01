import { useQuery } from '@tanstack/react-query'
import { ScrollText, Search, SlidersHorizontal } from 'lucide-react'
import { useState } from 'react'
import {
  claves,
  consultarAuditoria,
  listarUsuarios,
} from '../api/servicios'
import {
  ENTIDADES_AUDITADAS,
  type FiltrosDeAuditoria,
} from '../api/tipos'
import { Boton } from '../ui/Boton'
import { Campo, Entrada, Selector } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { acortarId, formatearFechaHora } from '../utils/formato'

const filtrosVacios: FiltrosDeAuditoria = {
  usuarioId: '',
  entidad: '',
  desde: '',
  hasta: '',
}

export function PaginaAuditoria() {
  const [filtros, setFiltros] = useState<FiltrosDeAuditoria>(filtrosVacios)

  const usuarios = useQuery({
    queryKey: claves.usuarios,
    queryFn: listarUsuarios,
  })

  const auditoria = useQuery({
    queryKey: claves.auditoria(filtros),
    queryFn: () => consultarAuditoria(filtros),
  })

  const usuariosPorId = new Map(
    (usuarios.data ?? []).map((usuario) => [usuario.id, usuario]),
  )

  const actualizar = (clave: keyof FiltrosDeAuditoria, valor: string) => {
    setFiltros((actuales) => ({ ...actuales, [clave]: valor }))
  }

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Administración"
        titulo="Auditoría"
        descripcion="Historial inmutable de las acciones sensibles del sistema: quién actuó, sobre qué entidad y cuándo."
        acciones={
          <Boton
            variante="secundario"
            tamano="sm"
            onClick={() => setFiltros(filtrosVacios)}
            icono={<SlidersHorizontal className="size-3.5" />}
          >
            Limpiar filtros
          </Boton>
        }
      />

      <section className="tarjeta p-4">
        <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
          <Campo etiqueta="Usuario" htmlFor="usuario-auditoria">
            <Selector
              id="usuario-auditoria"
              value={filtros.usuarioId ?? ''}
              onChange={(evento) => actualizar('usuarioId', evento.target.value)}
            >
              <option value="">Todos</option>
              {(usuarios.data ?? []).map((usuario) => (
                <option key={usuario.id} value={usuario.id}>
                  {usuario.nombre} · {usuario.correo}
                </option>
              ))}
            </Selector>
          </Campo>

          <Campo etiqueta="Entidad" htmlFor="entidad-auditoria">
            <Selector
              id="entidad-auditoria"
              value={filtros.entidad ?? ''}
              onChange={(evento) => actualizar('entidad', evento.target.value)}
            >
              <option value="">Todas</option>
              {ENTIDADES_AUDITADAS.map((entidad) => (
                <option key={entidad} value={entidad}>
                  {entidad}
                </option>
              ))}
            </Selector>
          </Campo>

          <Campo etiqueta="Desde" htmlFor="desde-auditoria">
            <Entrada
              id="desde-auditoria"
              type="date"
              value={filtros.desde ?? ''}
              onChange={(evento) => actualizar('desde', evento.target.value)}
            />
          </Campo>

          <Campo etiqueta="Hasta" htmlFor="hasta-auditoria">
            <Entrada
              id="hasta-auditoria"
              type="date"
              value={filtros.hasta ?? ''}
              onChange={(evento) => actualizar('hasta', evento.target.value)}
            />
          </Campo>
        </div>
        <p className="mt-3 flex items-center gap-1.5 text-xs text-stone-500">
          <Search className="size-3.5" />
          {auditoria.isFetching
            ? 'Consultando el historial…'
            : `${auditoria.data?.length ?? 0} registro(s) con estos filtros`}
        </p>
      </section>

      {auditoria.isError ? (
        <AlertaDeError error={auditoria.error} onReintentar={() => auditoria.refetch()} />
      ) : auditoria.isPending ? (
        <Cargando mensaje="Cargando auditoría…" />
      ) : auditoria.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="Sin registros para estos filtros"
            descripcion="Prueba con otro usuario, entidad o rango de fechas."
            icono={<ScrollText className="size-7" />}
          />
        </div>
      ) : (
        <div className="tarjeta overflow-hidden">
          <div className="overflow-x-auto">
            <table className="tabla-biblioteca min-w-[980px]">
              <thead>
                <tr>
                  <th>Fecha</th>
                  <th>Usuario</th>
                  <th>Acción</th>
                  <th>Entidad</th>
                  <th>Identificador</th>
                  <th>Detalle</th>
                </tr>
              </thead>
              <tbody>
                {auditoria.data.map((registro) => {
                  const usuario = usuariosPorId.get(registro.usuarioQueActuo)

                  return (
                    <tr key={registro.id}>
                      <td className="whitespace-nowrap text-xs">
                        {formatearFechaHora(registro.fechaHora)}
                      </td>
                      <td>
                        {usuario ? (
                          <>
                            <p className="text-sm font-semibold text-stone-800">
                              {usuario.nombre}
                            </p>
                            <p className="text-xs text-stone-500">{usuario.correo}</p>
                          </>
                        ) : (
                          <span className="font-mono text-xs text-stone-500">
                            {acortarId(registro.usuarioQueActuo)}
                          </span>
                        )}
                      </td>
                      <td>
                        <Insignia tono="azul">{registro.accion}</Insignia>
                      </td>
                      <td className="text-xs font-medium text-stone-700">
                        {registro.entidadAfectada}
                      </td>
                      <td className="font-mono text-[0.68rem] text-stone-500">
                        {acortarId(registro.entidadId)}
                      </td>
                      <td>
                        {registro.valorAnterior || registro.valorNuevo ? (
                          <details className="group max-w-sm">
                            <summary className="cursor-pointer text-xs font-semibold text-[#2d6a62] hover:underline">
                              Ver valores
                            </summary>
                            <div className="mt-2 space-y-1 rounded-xl bg-stone-50 p-2 text-[0.68rem] leading-5 text-stone-600">
                              {registro.valorAnterior ? (
                                <p>
                                  <span className="font-semibold">Antes:</span>{' '}
                                  <span className="break-all">{registro.valorAnterior}</span>
                                </p>
                              ) : null}
                              {registro.valorNuevo ? (
                                <p>
                                  <span className="font-semibold">Después:</span>{' '}
                                  <span className="break-all">{registro.valorNuevo}</span>
                                </p>
                              ) : null}
                            </div>
                          </details>
                        ) : (
                          <span className="text-xs text-stone-400">—</span>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
          <div className="border-t border-stone-100 px-4 py-3 text-xs leading-5 text-stone-500">
            La auditoría es de sólo lectura: la API no expone operaciones para editar ni borrar
            estos registros.
          </div>
        </div>
      )}
    </div>
  )
}
