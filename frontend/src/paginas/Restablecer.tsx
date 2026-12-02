import { zodResolver } from '@hookform/resolvers/zod'
import { CheckCircle2, KeyRound } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useSearchParams } from 'react-router-dom'
import { z } from 'zod'
import { restablecerContrasena } from '../api/servicios'
import { MarcoPublico } from '../componentes/MarcoPublico'
import { Boton } from '../ui/Boton'
import { Campo, Entrada } from '../ui/Campo'
import { mensajeDeError } from '../ui/mensajes'

const esquema = z
  .object({
    codigo: z.string().min(1, 'El código es obligatorio.'),
    contrasenaNueva: z
      .string()
      .min(8, 'La contraseña debe tener al menos 8 caracteres.')
      .regex(/[A-Za-z]/, 'La contraseña debe incluir al menos una letra.')
      .regex(/\d/, 'La contraseña debe incluir al menos un número.'),
    confirmar: z.string().min(1, 'Confirma la contraseña.'),
  })
  .refine((datos) => datos.contrasenaNueva === datos.confirmar, {
    message: 'Las contraseñas no coinciden.',
    path: ['confirmar'],
  })

type Formulario = z.infer<typeof esquema>

export function PaginaRestablecer() {
  const [parametros] = useSearchParams()
  const [error, setError] = useState<string | null>(null)
  const [listo, setListo] = useState(false)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: {
      codigo: parametros.get('codigo') ?? '',
      contrasenaNueva: '',
      confirmar: '',
    },
  })

  const enviar = async (datos: Formulario) => {
    setError(null)

    try {
      await restablecerContrasena(datos.codigo.trim(), datos.contrasenaNueva)
      setListo(true)
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    }
  }

  return (
    <MarcoPublico
      titulo="Define una contraseña nueva"
      descripcion="Usa el código que llegó a tu correo. Al guardar, se cerrarán todas tus sesiones abiertas."
      pie={
        <p>
          <Link to="/recuperar" className="enlace">
            Pedir un código nuevo
          </Link>
        </p>
      }
    >
      {listo ? (
        <div className="space-y-5">
          <div className="flex items-start gap-3 rounded-2xl border border-emerald-200 bg-emerald-50 p-4 text-emerald-900">
            <CheckCircle2 className="mt-0.5 size-5 shrink-0" />
            <div>
              <p className="font-semibold">Contraseña actualizada</p>
              <p className="mt-1 text-sm leading-6">
                Tus sesiones anteriores se cerraron. Ya puedes entrar con la contraseña nueva.
              </p>
            </div>
          </div>

          <Link
            to="/ingresar"
            className="flex min-h-11 items-center justify-center rounded-xl bg-[#16302d] px-4 py-2 text-sm font-semibold text-white transition hover:bg-[#234743]"
          >
            Iniciar sesión
          </Link>
        </div>
      ) : (
        <form onSubmit={handleSubmit(enviar)} className="space-y-4" noValidate>
          <Campo
            etiqueta="Código de recuperación"
            htmlFor="codigo"
            error={errors.codigo?.message}
            ayuda="Es el código que recibiste por correo."
            requerido
          >
            <Entrada
              id="codigo"
              autoComplete="one-time-code"
              placeholder="Pega aquí tu código"
              error={Boolean(errors.codigo)}
              {...register('codigo')}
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
              placeholder="Nueva contraseña"
              error={Boolean(errors.contrasenaNueva)}
              {...register('contrasenaNueva')}
            />
          </Campo>

          <Campo
            etiqueta="Confirmar contraseña"
            htmlFor="confirmar"
            error={errors.confirmar?.message}
            requerido
          >
            <Entrada
              id="confirmar"
              type="password"
              autoComplete="new-password"
              placeholder="Repite la contraseña"
              error={Boolean(errors.confirmar)}
              {...register('confirmar')}
            />
          </Campo>

          {error ? (
            <div className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-700" role="alert">
              {error}
            </div>
          ) : null}

          <Boton
            type="submit"
            bloque
            tamano="lg"
            cargando={isSubmitting}
            icono={<KeyRound className="size-4" />}
          >
            Guardar contraseña nueva
          </Boton>
        </form>
      )}
    </MarcoPublico>
  )
}
