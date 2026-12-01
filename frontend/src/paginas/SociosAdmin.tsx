import { useQuery } from '@tanstack/react-query'
import { Users } from 'lucide-react'
import { claves, listarSocios, listarUsuarios } from '../api/servicios'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { acortarId, formatearFecha } from '../utils/formato'

export function PaginaSociosAdmin() {
  const socios = useQuery({
    queryKey: claves.socios,
    queryFn: listarSocios,
  })

  const usuarios = useQuery({
    queryKey: claves.usuarios,
    queryFn: listarUsuarios,
  })

  const usuariosPorId = new Map(
    (usuarios.data ?? []).map((usuario) => [usuario.id, usuario]),
  )

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Administración"
        titulo="Socios"
        descripcion="Inscripciones de la biblioteca, cupos y estado de cada socio."
      />

      {socios.isError ? (
        <AlertaDeError error={socios.error} onReintentar={() => socios.refetch()} />
      ) : socios.isPending ? (
        <Cargando mensaje="Cargando socios…" />
      ) : socios.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="Aún no hay socios"
            descripcion="El socio se crea automáticamente cuando un usuario inicia sesión por primera vez."
            icono={<Users className="size-7" />}
          />
        </div>
      ) : (
        <div className="tarjeta overflow-hidden">
          <div className="overflow-x-auto">
            <table className="tabla-biblioteca min-w-[760px]">
              <thead>
                <tr>
                  <th>Número de socio</th>
                  <th>Usuario</th>
                  <th>Alta</th>
                  <th>Cupos</th>
                  <th>Estado</th>
                </tr>
              </thead>
              <tbody>
                {socios.data.map((socio) => {
                  const usuario = usuariosPorId.get(socio.usuarioId)

                  return (
                    <tr key={socio.id}>
                      <td>
                        <p className="font-mono text-xs font-semibold text-stone-800">
                          {socio.numeroSocio}
                        </p>
                        <p className="mt-0.5 font-mono text-[0.65rem] text-stone-400">
                          {acortarId(socio.id)}
                        </p>
                      </td>
                      <td>
                        {usuario ? (
                          <>
                            <p className="font-semibold text-stone-800">{usuario.nombre}</p>
                            <p className="text-xs text-stone-500">{usuario.correo}</p>
                          </>
                        ) : (
                          <span className="font-mono text-xs text-stone-500">
                            {acortarId(socio.usuarioId)}
                          </span>
                        )}
                      </td>
                      <td className="whitespace-nowrap text-xs">{formatearFecha(socio.altaEn)}</td>
                      <td>
                        <p className="text-xs text-stone-600">
                          {socio.limitePrestamosSimultaneos} simultáneos
                        </p>
                        <p className="text-xs text-stone-500">
                          {socio.limitePrestamosVencidos} vencidos
                        </p>
                      </td>
                      <td>
                        <Insignia tono={socio.activo ? 'verde' : 'rojo'} punto>
                          {socio.activo ? 'Activo' : 'Inactivo'}
                        </Insignia>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
          <div className="border-t border-stone-100 px-4 py-3 text-xs leading-5 text-stone-500">
            El identificador del socio coincide con el del usuario. Los cupos se fijan al crear
            la inscripción y los aplica el servicio de préstamos.
          </div>
        </div>
      )}
    </div>
  )
}
