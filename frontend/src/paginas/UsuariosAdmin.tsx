import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Ban,
  KeyRound,
  ShieldCheck,
  UserCheck,
  Users,
} from 'lucide-react'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  cambiarRol,
  claves,
  desactivarUsuario,
  listarUsuarios,
  reactivarUsuario,
  restablecerContrasenaDeUsuario,
} from '../api/servicios'
import type { Rol, UsuarioAdministrado } from '../api/tipos'
import { useSesion } from '../sesion/useSesion'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { Campo, Selector } from '../ui/Campo'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { tonoDeRol } from '../ui/tonos'
import { Modal } from '../ui/Modal'
import { formatearFecha, formatearFechaHora, iniciales } from '../utils/formato'

export function PaginaUsuariosAdmin() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const { usuario: usuarioActual, salir } = useSesion()
  const navegar = useNavigate()
  const [cambioRol, setCambioRol] = useState<UsuarioAdministrado | null>(null)
  const [rolSeleccionado, setRolSeleccionado] = useState<Rol>('Estandar')

  const usuarios = useQuery({
    queryKey: claves.usuarios,
    queryFn: listarUsuarios,
  })

  const invalidar = () =>
    clienteDeConsultas.invalidateQueries({ queryKey: claves.usuarios })

  const mutacionDeRol = useMutation({
    mutationFn: ({ usuarioId, rol }: { usuarioId: string; rol: Rol }) =>
      cambiarRol(usuarioId, rol),
    onSuccess: async (resultado) => {
      mostrar(
        `Rol actualizado a ${resultado.rolNuevo}. Se cerraron ${resultado.sesionesCerradas} sesión(es).`,
        'exito',
      )
      setCambioRol(null)
      await invalidar()

      if (resultado.usuarioId === usuarioActual?.id) {
        await salir()
        navegar('/ingresar', { replace: true })
      }
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const mutacionDeEstado = useMutation({
    mutationFn: ({ usuarioId, activar }: { usuarioId: string; activar: boolean }) =>
      activar ? reactivarUsuario(usuarioId) : desactivarUsuario(usuarioId),
    onSuccess: async (resultado) => {
      mostrar(
        resultado.activo
          ? 'Usuario reactivado. Ya puede iniciar sesión.'
          : 'Usuario desactivado y sus sesiones cerradas.',
        'exito',
      )
      await invalidar()

      if (resultado.usuarioId === usuarioActual?.id) {
        await salir()
        navegar('/ingresar', { replace: true })
      }
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const mutacionDeRestablecimiento = useMutation({
    mutationFn: (usuarioId: string) => restablecerContrasenaDeUsuario(usuarioId),
    onSuccess: async (resultado) => {
      mostrar(resultado.mensaje, 'exito')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const abrirCambioDeRol = (usuario: UsuarioAdministrado) => {
    setRolSeleccionado(usuario.rol)
    setCambioRol(usuario)
  }

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Administración"
        titulo="Usuarios"
        descripcion="Gestiona roles, cuentas activas y restablecimientos de contraseña."
      />

      {usuarios.isError ? (
        <AlertaDeError error={usuarios.error} onReintentar={() => usuarios.refetch()} />
      ) : usuarios.isPending ? (
        <Cargando mensaje="Cargando usuarios…" />
      ) : usuarios.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="No hay usuarios"
            descripcion="El alta de cuentas se hace desde el registro público."
            icono={<Users className="size-7" />}
          />
        </div>
      ) : (
        <div className="tarjeta overflow-hidden">
          <div className="overflow-x-auto">
            <table className="tabla-biblioteca min-w-[980px]">
              <thead>
                <tr>
                  <th>Usuario</th>
                  <th>Rol</th>
                  <th>Estado</th>
                  <th>Alta</th>
                  <th>Contraseña</th>
                  <th className="text-right">Acciones</th>
                </tr>
              </thead>
              <tbody>
                {usuarios.data.map((usuario) => {
                  const esUnoMismo = usuario.id === usuarioActual?.id

                  return (
                    <tr key={usuario.id}>
                      <td>
                        <div className="flex items-center gap-3">
                          <span className="flex size-9 shrink-0 items-center justify-center rounded-full bg-stone-100 text-xs font-bold text-stone-600">
                            {iniciales(usuario.nombre)}
                          </span>
                          <div>
                            <p className="font-semibold text-stone-800">
                              {usuario.nombre}
                              {esUnoMismo ? (
                                <span className="ml-2 text-[0.65rem] font-bold uppercase tracking-wide text-[#2d6a62]">
                                  Tú
                                </span>
                              ) : null}
                            </p>
                            <p className="text-xs text-stone-500">{usuario.correo}</p>
                          </div>
                        </div>
                      </td>
                      <td>
                        <Insignia tono={tonoDeRol(usuario.rol)}>{usuario.rol}</Insignia>
                      </td>
                      <td>
                        <Insignia tono={usuario.activo ? 'verde' : 'rojo'} punto>
                          {usuario.activo ? 'Activo' : 'Inactivo'}
                        </Insignia>
                      </td>
                      <td className="whitespace-nowrap text-xs">{formatearFecha(usuario.creadoEn)}</td>
                      <td className="whitespace-nowrap text-xs">
                        {usuario.passwordCambiadoEn
                          ? formatearFechaHora(usuario.passwordCambiadoEn)
                          : 'Sin cambio'}
                      </td>
                      <td>
                        <div className="flex flex-wrap justify-end gap-1.5">
                          <Boton
                            variante="secundario"
                            tamano="sm"
                            onClick={() => abrirCambioDeRol(usuario)}
                            icono={<ShieldCheck className="size-3.5" />}
                          >
                            Rol
                          </Boton>
                          <Boton
                            variante={usuario.activo ? 'secundario' : 'primario'}
                            tamano="sm"
                            disabled={esUnoMismo}
                            cargando={
                              mutacionDeEstado.isPending &&
                              mutacionDeEstado.variables?.usuarioId === usuario.id
                            }
                            onClick={() => {
                              if (
                                usuario.activo &&
                                !window.confirm(
                                  `¿Desactivar a ${usuario.nombre}? Se cerrarán sus sesiones abiertas.`,
                                )
                              ) {
                                return
                              }
                              mutacionDeEstado.mutate({
                                usuarioId: usuario.id,
                                activar: !usuario.activo,
                              })
                            }}
                            icono={
                              usuario.activo ? (
                                <Ban className="size-3.5" />
                              ) : (
                                <UserCheck className="size-3.5" />
                              )
                            }
                          >
                            {usuario.activo ? 'Desactivar' : 'Reactivar'}
                          </Boton>
                          <Boton
                            variante="fantasma"
                            tamano="sm"
                            cargando={
                              mutacionDeRestablecimiento.isPending &&
                              mutacionDeRestablecimiento.variables === usuario.id
                            }
                            onClick={() => {
                              if (
                                window.confirm(
                                  `¿Forzar el restablecimiento de contraseña de ${usuario.nombre}? Se enviará un código a su correo.`,
                                )
                              ) {
                                mutacionDeRestablecimiento.mutate(usuario.id)
                              }
                            }}
                            icono={<KeyRound className="size-3.5" />}
                          >
                            Restablecer
                          </Boton>
                        </div>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
          <div className="border-t border-stone-100 px-4 py-3 text-xs leading-5 text-stone-500">
            No puedes desactivar tu propia cuenta. Cambiar tu propio rol cierra tu sesión y te
            devuelve al acceso.
          </div>
        </div>
      )}

      <Modal
        abierto={Boolean(cambioRol)}
        onCerrar={() => setCambioRol(null)}
        titulo="Cambiar rol"
        descripcion={
          cambioRol ? `${cambioRol.nombre} · ${cambioRol.correo}` : undefined
        }
      >
        <form
          className="space-y-4"
          onSubmit={(evento) => {
            evento.preventDefault()
            if (!cambioRol) return
            mutacionDeRol.mutate({
              usuarioId: cambioRol.id,
              rol: rolSeleccionado,
            })
          }}
        >
          <Campo
            etiqueta="Rol del usuario"
            htmlFor="rol"
            ayuda="Cambiar el rol cierra todas las sesiones abiertas del usuario."
            requerido
          >
            <Selector
              id="rol"
              value={rolSeleccionado}
              onChange={(evento) => setRolSeleccionado(evento.target.value as Rol)}
            >
              <option value="Estandar">Estándar</option>
              <option value="Administrador">Administrador</option>
            </Selector>
          </Campo>
          <div className="flex justify-end gap-2">
            <Boton variante="fantasma" onClick={() => setCambioRol(null)}>
              Cancelar
            </Boton>
            <Boton
              type="submit"
              cargando={mutacionDeRol.isPending}
              icono={<ShieldCheck className="size-4" />}
            >
              Guardar cambio
            </Boton>
          </div>
        </form>
      </Modal>
    </div>
  )
}
