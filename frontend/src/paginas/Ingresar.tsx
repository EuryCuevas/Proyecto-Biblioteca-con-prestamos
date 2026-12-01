import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, EyeOff, LogIn } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom'
import { z } from 'zod'
import { ErrorApi } from '../api/cliente'
import { MarcoPublico } from '../componentes/MarcoPublico'
import { useSesion } from '../sesion/SesionContext'
import { Boton } from '../ui/Boton'
import { Campo, Entrada } from '../ui/Campo'
import { mensajeDeError } from '../ui/Estados'

const esquema = z.object({
  correo: z.string().min(1, 'El correo es obligatorio.').email('Escribe un correo válido.'),
  contrasena: z.string().min(1, 'La contraseña es obligatoria.'),
})

type Formulario = z.infer<typeof esquema>

interface EstadoDeNavegacion {
  desde?: string
  mensaje?: string
}

export function PaginaIngresar() {
  const { usuario, entrar } = useSesion()
  const navegar = useNavigate()
  const ubicacion = useLocation()
  const estado = ubicacion.state as EstadoDeNavegacion | null
  const [verContrasena, setVerContrasena] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: { correo: '', contrasena: '' },
  })

  if (usuario) {
    return <Navigate to="/" replace />
  }

  const enviar = async (datos: Formulario) => {
    setError(null)

    try {
      await entrar(datos.correo.trim(), datos.contrasena)
      navegar(estado?.desde ?? '/', { replace: true })
    } catch (fallo) {
      setError(
        fallo instanceof ErrorApi && fallo.estado === 401
          ? 'El correo o la contraseña no son correctos.'
          : mensajeDeError(fallo),
      )
    }
  }

  return (
    <MarcoPublico
      titulo="Bienvenido de nuevo"
      descripcion="Entra con tu cuenta para consultar el catálogo, tus préstamos y tus permisos."
      pie={
        <p>
          ¿Aún no tienes cuenta?{' '}
          <Link to="/registro" className="enlace">
            Crear una cuenta
          </Link>
        </p>
      }
    >
      <div className="space-y-5">
        {estado?.mensaje ? (
          <div className="rounded-xl border border-sky-200 bg-sky-50 px-4 py-3 text-sm text-sky-800">
            {estado.mensaje}
          </div>
        ) : null}

        <form onSubmit={handleSubmit(enviar)} className="space-y-4" noValidate>
          <Campo
            etiqueta="Correo electrónico"
            htmlFor="correo"
            error={errors.correo?.message}
            requerido
          >
            <Entrada
              id="correo"
              type="email"
              autoComplete="email"
              placeholder="tu.correo@itla.edu.do"
              error={Boolean(errors.correo)}
              {...register('correo')}
            />
          </Campo>

          <Campo
            etiqueta="Contraseña"
            htmlFor="contrasena"
            error={errors.contrasena?.message}
            requerido
          >
            <div className="relative">
              <Entrada
                id="contrasena"
                type={verContrasena ? 'text' : 'password'}
                autoComplete="current-password"
                placeholder="Tu contraseña"
                className="pr-11"
                error={Boolean(errors.contrasena)}
                {...register('contrasena')}
              />
              <button
                type="button"
                onClick={() => setVerContrasena((valor) => !valor)}
                className="absolute inset-y-0 right-0 flex w-11 items-center justify-center text-stone-400 transition hover:text-stone-700"
                aria-label={verContrasena ? 'Ocultar contraseña' : 'Mostrar contraseña'}
              >
                {verContrasena ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
              </button>
            </div>
          </Campo>

          {error ? (
            <div
              className="rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm font-medium text-red-700"
              role="alert"
            >
              {error}
            </div>
          ) : null}

          <Boton
            type="submit"
            bloque
            tamano="lg"
            cargando={isSubmitting}
            icono={<LogIn className="size-4" />}
          >
            Iniciar sesión
          </Boton>
        </form>

        <div className="border-t border-stone-200 pt-4 text-sm">
          <Link to="/recuperar" className="enlace">
            Olvidé mi contraseña
          </Link>
        </div>
      </div>
    </MarcoPublico>
  )
}
