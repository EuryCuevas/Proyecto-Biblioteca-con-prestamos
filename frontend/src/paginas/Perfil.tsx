import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQuery } from '@tanstack/react-query'
import { BookOpen, KeyRound, LogOut, Mail, ShieldCheck, UserRound } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { cambiarContrasenaPropia, claves, consultarMiSocio } from '../api/servicios'
import { useSesion } from '../sesion/useSesion'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { Campo, Entrada } from '../ui/Campo'
import { AlertaDeError, Cargando } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { tonoDeRol } from '../ui/tonos'
import { formatearFecha, iniciales } from '../utils/formato'

const esquema = z
  .object({
    contrasenaActual: z.string().min(1, 'Escribe tu contraseña actual.'),
    contrasenaNueva: z
      .string()
      .min(8, 'La contraseña debe tener al menos 8 caracteres.')
      .regex(/[A-Za-z]/, 'La contraseña debe incluir al menos una letra.')
      .regex(/\d/, 'La contraseña debe incluir al menos un número.'),
    confirmar: z.string().min(1, 'Confirma la contraseña nueva.'),
  })
  .refine((datos) => datos.contrasenaNueva === datos.confirmar, {
    message: 'Las contraseñas no coinciden.',
    path: ['confirmar'],
  })

type Formulario = z.infer<typeof esquema>

export function PaginaPerfil() {
  const { usuario, salir } = useSesion()
  const navegar = useNavigate()
  const { mostrar } = useAvisos()

  const socio = useQuery({
    queryKey: claves.miSocio,
    queryFn: consultarMiSocio,
  })

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: { contrasenaActual: '', contrasenaNueva: '', confirmar: '' },
  })

  const cambio = useMutation({
    mutationFn: (datos: Formulario) =>
      cambiarContrasenaPropia(datos.contrasenaActual, datos.contrasenaNueva),
    onSuccess: async () => {
      reset()
      mostrar('Contraseña actualizada. Vuelve a iniciar sesión.', 'exito')
      await salir()
      navegar('/ingresar', {
        replace: true,
        state: {
          mensaje: 'Tu contraseña cambió y las sesiones anteriores se cerraron.',
        },
      })
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  if (!usuario) {
    return null
  }

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Cuenta"
        titulo="Mi perfil"
        descripcion="Tus datos de acceso, tu inscripción como socio y la contraseña de la cuenta."
        acciones={
          <Boton
            variante="secundario"
            onClick={async () => {
              await salir()
              navegar('/ingresar', { replace: true })
            }}
            icono={<LogOut className="size-4" />}
          >
            Cerrar sesión
          </Boton>
        }
      />

      <div className="grid gap-5 lg:grid-cols-[0.85fr_1.15fr]">
        <section className="space-y-5">
          <div className="tarjeta overflow-hidden">
            <div className="bg-[#16302d] px-5 py-6 text-white">
              <div className="flex items-center gap-4">
                <div className="flex size-16 items-center justify-center rounded-2xl bg-[#d9a05b] text-xl font-bold text-[#16302d]">
                  {iniciales(usuario.nombre)}
                </div>
                <div className="min-w-0">
                  <p className="font-serif text-2xl leading-tight">{usuario.nombre}</p>
                  <p className="mt-1 truncate text-sm text-stone-300">{usuario.correo}</p>
                </div>
              </div>
            </div>
            <dl className="divide-y divide-stone-100 px-5">
              <div className="flex items-center justify-between gap-3 py-3">
                <dt className="flex items-center gap-2 text-sm text-stone-500">
                  <UserRound className="size-4" /> Identificador
                </dt>
                <dd className="max-w-[12rem] truncate font-mono text-xs text-stone-700">
                  {usuario.id}
                </dd>
              </div>
              <div className="flex items-center justify-between gap-3 py-3">
                <dt className="flex items-center gap-2 text-sm text-stone-500">
                  <ShieldCheck className="size-4" /> Rol
                </dt>
                <dd>
                  <Insignia tono={tonoDeRol(usuario.rol)}>{usuario.rol}</Insignia>
                </dd>
              </div>
              <div className="flex items-center justify-between gap-3 py-3">
                <dt className="flex items-center gap-2 text-sm text-stone-500">
                  <Mail className="size-4" /> Correo
                </dt>
                <dd className="truncate text-sm text-stone-700">{usuario.correo}</dd>
              </div>
            </dl>
          </div>

          <div className="tarjeta p-5">
            <div className="flex items-center gap-2">
              <BookOpen className="size-4 text-[#2d6a62]" />
              <h2 className="font-serif text-xl text-[#16302d]">Inscripción de socio</h2>
            </div>

            {socio.isError ? (
              <AlertaDeError error={socio.error} onReintentar={() => socio.refetch()} />
            ) : socio.isPending ? (
              <Cargando mensaje="Consultando tu socio…" className="min-h-24" />
            ) : socio.data ? (
              <dl className="mt-4 space-y-3 text-sm">
                <div className="rounded-xl bg-stone-50 px-3 py-2.5">
                  <dt className="etiqueta">Número de socio</dt>
                  <dd className="mt-1 font-mono text-base font-bold text-[#16302d]">
                    {socio.data.numeroSocio}
                  </dd>
                </div>
                <div className="grid grid-cols-2 gap-2">
                  <div className="rounded-xl bg-stone-50 px-3 py-2.5">
                    <dt className="etiqueta">Alta</dt>
                    <dd className="mt-1 text-stone-700">{formatearFecha(socio.data.altaEn)}</dd>
                  </div>
                  <div className="rounded-xl bg-stone-50 px-3 py-2.5">
                    <dt className="etiqueta">Estado</dt>
                    <dd className="mt-1">
                      <Insignia tono={socio.data.activo ? 'verde' : 'rojo'} punto>
                        {socio.data.activo ? 'Activo' : 'Inactivo'}
                      </Insignia>
                    </dd>
                  </div>
                </div>
                <div className="grid grid-cols-2 gap-2">
                  <div className="rounded-xl bg-stone-50 px-3 py-2.5">
                    <dt className="etiqueta">Préstamos simultáneos</dt>
                    <dd className="mt-1 font-serif text-2xl text-[#16302d]">
                      {socio.data.limitePrestamosSimultaneos}
                    </dd>
                  </div>
                  <div className="rounded-xl bg-stone-50 px-3 py-2.5">
                    <dt className="etiqueta">Préstamos vencidos</dt>
                    <dd className="mt-1 font-serif text-2xl text-[#16302d]">
                      {socio.data.limitePrestamosVencidos}
                    </dd>
                  </div>
                </div>
              </dl>
            ) : (
              <p className="mt-3 text-sm text-stone-500">No hay inscripción de socio.</p>
            )}
          </div>
        </section>

        <section className="tarjeta p-5 sm:p-6">
          <div className="flex items-start gap-3">
            <span className="flex size-11 shrink-0 items-center justify-center rounded-2xl bg-amber-50 text-amber-700">
              <KeyRound className="size-5" />
            </span>
            <div>
              <h2 className="font-serif text-xl text-[#16302d]">Cambiar contraseña</h2>
              <p className="mt-1 text-sm leading-6 text-stone-600">
                Al guardar, la API cierra todas tus sesiones abiertas. Tendrás que entrar de nuevo
                con la contraseña nueva.
              </p>
            </div>
          </div>

          <form
            className="mt-5 space-y-4"
            onSubmit={handleSubmit((datos) => cambio.mutate(datos))}
            noValidate
          >
            <Campo
              etiqueta="Contraseña actual"
              htmlFor="contrasenaActual"
              error={errors.contrasenaActual?.message}
              requerido
            >
              <Entrada
                id="contrasenaActual"
                type="password"
                autoComplete="current-password"
                error={Boolean(errors.contrasenaActual)}
                {...register('contrasenaActual')}
              />
            </Campo>

            <Campo
              etiqueta="Contraseña nueva"
              htmlFor="contrasenaNueva"
              error={errors.contrasenaNueva?.message}
              ayuda="Mínimo 8 caracteres, con letras y números."
              requerido
            >
              <Entrada
                id="contrasenaNueva"
                type="password"
                autoComplete="new-password"
                error={Boolean(errors.contrasenaNueva)}
                {...register('contrasenaNueva')}
              />
            </Campo>

            <Campo
              etiqueta="Confirmar contraseña nueva"
              htmlFor="confirmar-perfil"
              error={errors.confirmar?.message}
              requerido
            >
              <Entrada
                id="confirmar-perfil"
                type="password"
                autoComplete="new-password"
                error={Boolean(errors.confirmar)}
                {...register('confirmar')}
              />
            </Campo>

            <Boton
              type="submit"
              cargando={isSubmitting || cambio.isPending}
              icono={<KeyRound className="size-4" />}
            >
              Guardar contraseña
            </Boton>
          </form>
        </section>
      </div>
    </div>
  )
}
