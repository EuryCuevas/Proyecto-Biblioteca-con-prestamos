import { useQuery } from '@tanstack/react-query'
import { CheckCircle2, MailWarning, Loader2 } from 'lucide-react'
import { Link, useSearchParams } from 'react-router-dom'
import { activarCuenta } from '../api/servicios'
import { MarcoPublico } from '../componentes/MarcoPublico'
import { mensajeDeError } from '../ui/mensajes'

export function PaginaActivar() {
  const [parametros] = useSearchParams()
  const token = parametros.get('token') ?? ''

  const activacion = useQuery({
    queryKey: ['activar', token],
    queryFn: () => activarCuenta(token),
    enabled: Boolean(token),
    retry: false,
    staleTime: Infinity,
    refetchOnWindowFocus: false,
  })

  return (
    <MarcoPublico
      titulo="Activa tu cuenta"
      descripcion="Estamos comprobando el enlace de activación. No cierres esta ventana."
      pie={
        <p>
          ¿Problemas con el enlace?{' '}
          <Link to="/ingresar" className="enlace">
            Volver al acceso
          </Link>
        </p>
      }
    >
      {!token ? (
        <div className="flex items-start gap-3 rounded-2xl border border-amber-200 bg-amber-50 p-4 text-amber-900">
          <MailWarning className="mt-0.5 size-5 shrink-0" />
          <div>
            <p className="font-semibold">Falta el enlace de activación</p>
            <p className="mt-1 text-sm leading-6">
              Abre el enlace completo que llegó a tu correo o pide uno nuevo desde el
              registro.
            </p>
          </div>
        </div>
      ) : activacion.isPending ? (
        <div className="flex min-h-40 flex-col items-center justify-center gap-3 text-stone-500">
          <Loader2 className="girando size-8 text-[#2d6a62]" aria-hidden />
          <p className="text-sm font-medium">Activando tu cuenta…</p>
        </div>
      ) : activacion.isError ? (
        <div className="space-y-4">
          <div className="flex items-start gap-3 rounded-2xl border border-red-200 bg-red-50 p-4 text-red-800">
            <MailWarning className="mt-0.5 size-5 shrink-0" />
            <div>
              <p className="font-semibold">No pudimos activar la cuenta</p>
              <p className="mt-1 text-sm leading-6">{mensajeDeError(activacion.error)}</p>
            </div>
          </div>
          <p className="text-sm leading-6 text-stone-600">
            El enlace pudo vencer o ya fue usado. Solicita uno nuevo desde la pantalla de
            registro.
          </p>
          <Link
            to="/registro"
            className="flex min-h-11 items-center justify-center rounded-xl border border-stone-300 bg-white px-4 py-2 text-sm font-semibold text-stone-800 transition hover:bg-stone-50"
          >
            Ir al registro
          </Link>
        </div>
      ) : (
        <div className="space-y-5">
          <div className="flex items-start gap-3 rounded-2xl border border-emerald-200 bg-emerald-50 p-4 text-emerald-900">
            <CheckCircle2 className="mt-0.5 size-5 shrink-0" />
            <div>
              <p className="font-semibold">Cuenta activa</p>
              <p className="mt-1 text-sm leading-6">{activacion.data.mensaje}</p>
            </div>
          </div>
          <Link
            to="/ingresar"
            className="flex min-h-11 items-center justify-center rounded-xl bg-[#16302d] px-4 py-2 text-sm font-semibold text-white transition hover:bg-[#234743]"
          >
            Iniciar sesión
          </Link>
        </div>
      )}
    </MarcoPublico>
  )
}
