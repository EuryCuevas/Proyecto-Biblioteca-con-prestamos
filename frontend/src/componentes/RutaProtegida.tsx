import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useSesion } from '../sesion/SesionContext'
import { Cargando } from '../ui/Estados'

export function RutaProtegida({ soloAdministrador = false }: { soloAdministrador?: boolean }) {
  const { usuario, cargando } = useSesion()
  const ubicacion = useLocation()

  if (cargando) {
    return (
      <div className="flex min-h-screen items-center justify-center">
        <Cargando mensaje="Comprobando tu sesión…" />
      </div>
    )
  }

  if (!usuario) {
    return (
      <Navigate
        to="/ingresar"
        replace
        state={{ desde: `${ubicacion.pathname}${ubicacion.search}` }}
      />
    )
  }

  if (soloAdministrador && usuario.rol !== 'Administrador') {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}

export function RutaSoloAdministrador() {
  const { usuario } = useSesion()

  if (usuario?.rol !== 'Administrador') {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}
