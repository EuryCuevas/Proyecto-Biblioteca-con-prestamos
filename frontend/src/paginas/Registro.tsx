import { zodResolver } from '@hookform/resolvers/zod'
import { CheckCircle2, MailCheck, UserPlus } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router-dom'
import { z } from 'zod'
import { ErrorApi } from '../api/cliente'
import { reenviarActivacion, registrarCuenta } from '../api/servicios'
import { MarcoPublico } from '../componentes/MarcoPublico'
import { Boton } from '../ui/Boton'
import { Campo, Entrada } from '../ui/Campo'
import { mensajeDeError } from '../ui/mensajes'
import { useAvisos } from '../ui/useAvisos'

const esquema = z
  .object({
    nombre: z.string().min(2, 'Escribe tu nombre completo.'),
    correo: z.string().min(1, 'El correo es obligatorio.').email('Escribe un correo válido.'),
    contrasena: z
      .string()
      .min(8, 'La contraseña debe tener al menos 8 caracteres.')
      .regex(/[A-Za-z]/, 'La contraseña debe incluir al menos una letra.')
      .regex(/\d/, 'La contraseña debe incluir al menos un número.'),
    confirmar: z.string().min(1, 'Confirma la contraseña.'),
  })
  .refine((datos) => datos.contrasena === datos.confirmar, {
    message: 'Las contraseñas no coinciden.',
    path: ['confirmar'],
  })

type Formulario = z.infer<typeof esquema>

export function PaginaRegistro() {
  const { mostrar } = useAvisos()
  const [error, setError] = useState<string | null>(null)
  const [registrado, setRegistrado] = useState<{ correo: string; mensaje: string } | null>(null)
  const [reenviando, setReenviando] = useState(false)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: { nombre: '', correo: '', contrasena: '', confirmar: '' },
  })

  const enviar = async (datos: Formulario) => {
    setError(null)

    try {
      const respuesta = await registrarCuenta(
        datos.nombre.trim(),
        datos.correo.trim(),
        datos.contrasena,
      )
      setRegistrado({ correo: datos.correo.trim(), mensaje: respuesta.mensaje })
    } catch (fallo) {
      if (fallo instanceof ErrorApi && fallo.estado === 409) {
        setError('Ese correo ya está registrado. Puedes iniciar sesión o recuperar tu contraseña.')
      } else {
        setError(mensajeDeError(fallo))
      }
    }
  }

  const reenviar = async () => {
    if (!registrado) {
      return
    }

    setReenviando(true)
    try {
      await reenviarActivacion(registrado.correo)
      mostrar('Si la cuenta sigue inactiva, enviamos un enlace nuevo.', 'exito')
    } catch (fallo) {
      mostrar(mensajeDeError(fallo), 'error')
    } finally {
      setReenviando(false)
    }
  }

  if (registrado) {
    return (
      <MarcoPublico
        titulo="Cuenta creada"
        descripcion="Solo falta un paso: abrir el enlace de activación que enviamos a tu correo."
        pie={
          <p>
            ¿Ya activaste tu cuenta?{' '}
            <Link to="/ingresar" className="enlace">
              Iniciar sesión
            </Link>
          </p>
        }
      >
        <div className="space-y-5">
          <div className="flex items-start gap-3 rounded-2xl border border-emerald-200 bg-emerald-50 p-4 text-emerald-900">
            <CheckCircle2 className="mt-0.5 size-5 shrink-0" />
            <div>
              <p className="font-semibold">Registro completado</p>
              <p className="mt-1 text-sm leading-6">{registrado.mensaje}</p>
              <p className="mt-2 text-sm font-medium">{registrado.correo}</p>
            </div>
          </div>

          <p className="text-sm leading-6 text-stone-600">
            Si no encuentras el correo, revisa la carpeta de spam o pide un enlace nuevo.
            El enlace vence, así que actívalo cuanto antes.
          </p>

          <Boton
            variante="secundario"
            bloque
            cargando={reenviando}
            onClick={reenviar}
            icono={<MailCheck className="size-4" />}
          >
            Reenviar enlace de activación
          </Boton>

          <Link
            to="/ingresar"
            className="flex min-h-11 items-center justify-center rounded-xl border border-[#16302d] bg-[#16302d] px-4 py-2 text-sm font-semibold text-white transition hover:bg-[#234743]"
          >
            Ir a iniciar sesión
          </Link>
        </div>
      </MarcoPublico>
    )
  }

  return (
    <MarcoPublico
      titulo="Crea tu cuenta"
      descripcion="Regístrate como socio de la biblioteca. Después activarás la cuenta desde el correo."
      pie={
        <p>
          ¿Ya tienes cuenta?{' '}
          <Link to="/ingresar" className="enlace">
            Iniciar sesión
          </Link>
        </p>
      }
    >
      <form onSubmit={handleSubmit(enviar)} className="space-y-4" noValidate>
        <Campo etiqueta="Nombre completo" htmlFor="nombre" error={errors.nombre?.message} requerido>
          <Entrada
            id="nombre"
            autoComplete="name"
            placeholder="Ana Martínez"
            error={Boolean(errors.nombre)}
            {...register('nombre')}
          />
        </Campo>

        <Campo etiqueta="Correo electrónico" htmlFor="correo" error={errors.correo?.message} requerido>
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
          ayuda="Mínimo 8 caracteres, con letras y números."
          requerido
        >
          <Entrada
            id="contrasena"
            type="password"
            autoComplete="new-password"
            placeholder="Crea una contraseña segura"
            error={Boolean(errors.contrasena)}
            {...register('contrasena')}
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
          icono={<UserPlus className="size-4" />}
        >
          Crear cuenta
        </Boton>
      </form>
    </MarcoPublico>
  )
}
