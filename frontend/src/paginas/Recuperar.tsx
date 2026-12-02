import { zodResolver } from '@hookform/resolvers/zod'
import { KeyRound, Send } from 'lucide-react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router-dom'
import { z } from 'zod'
import { solicitarRecuperacion } from '../api/servicios'
import { MarcoPublico } from '../componentes/MarcoPublico'
import { Boton } from '../ui/Boton'
import { Campo, Entrada } from '../ui/Campo'
import { mensajeDeError } from '../ui/mensajes'

const esquema = z.object({
  correo: z.string().min(1, 'El correo es obligatorio.').email('Escribe un correo válido.'),
})

type Formulario = z.infer<typeof esquema>

export function PaginaRecuperar() {
  const [error, setError] = useState<string | null>(null)
  const [enviado, setEnviado] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<Formulario>({
    resolver: zodResolver(esquema),
    defaultValues: { correo: '' },
  })

  const enviar = async (datos: Formulario) => {
    setError(null)

    try {
      const respuesta = await solicitarRecuperacion(datos.correo.trim())
      setEnviado(respuesta.mensaje)
    } catch (fallo) {
      setError(mensajeDeError(fallo))
    }
  }

  return (
    <MarcoPublico
      titulo="Recupera tu contraseña"
      descripcion="Te enviaremos un código de un solo uso al correo registrado."
      pie={
        <p>
          ¿La recordaste?{' '}
          <Link to="/ingresar" className="enlace">
            Volver a iniciar sesión
          </Link>
        </p>
      }
    >
      {enviado ? (
        <div className="space-y-5">
          <div className="flex items-start gap-3 rounded-2xl border border-sky-200 bg-sky-50 p-4 text-sky-900">
            <Send className="mt-0.5 size-5 shrink-0" />
            <div>
              <p className="font-semibold">Revisa tu correo</p>
              <p className="mt-1 text-sm leading-6">{enviado}</p>
            </div>
          </div>

          <p className="text-sm leading-6 text-stone-600">
            Si no llega en unos minutos, revisa el spam. También puedes pedir otro código
            desde esta misma pantalla.
          </p>

          <div className="flex flex-col gap-2">
            <Link
              to="/restablecer"
              className="flex min-h-11 items-center justify-center gap-2 rounded-xl bg-[#16302d] px-4 py-2 text-sm font-semibold text-white transition hover:bg-[#234743]"
            >
              <KeyRound className="size-4" />
              Ya tengo mi código
            </Link>
            <Boton variante="secundario" onClick={() => setEnviado(null)}>
              Pedir otro código
            </Boton>
          </div>
        </div>
      ) : (
        <form onSubmit={handleSubmit(enviar)} className="space-y-4" noValidate>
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
            icono={<Send className="size-4" />}
          >
            Enviar código de recuperación
          </Boton>
        </form>
      )}
    </MarcoPublico>
  )
}
