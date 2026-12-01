import { useQuery } from '@tanstack/react-query'
import {
  BarChart3,
  Bell,
  BookOpen,
  ClipboardList,
  FileText,
  Home,
  Library,
  LogOut,
  Mail,
  Menu,
  ShieldCheck,
  Users,
  X,
  UserRound,
  BookMarked,
  ListChecks,
  ScrollText,
} from 'lucide-react'
import { useState, type ComponentType } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { claves, listarNotificaciones } from '../api/servicios'
import { useSesion } from '../sesion/SesionContext'
import { iniciales } from '../utils/formato'
import { cn } from '../ui/cn'

interface Enlace {
  a: string
  texto: string
  icono: ComponentType<{ className?: string }>
  exacto?: boolean
}

const enlacesGenerales: Enlace[] = [
  { a: '/', texto: 'Inicio', icono: Home, exacto: true },
  { a: '/catalogo', texto: 'Catálogo', icono: Library },
  { a: '/mis-prestamos', texto: 'Mis préstamos', icono: BookOpen },
  { a: '/mis-permisos', texto: 'Permisos', icono: ClipboardList },
  { a: '/bandeja', texto: 'Notificaciones', icono: Bell },
  { a: '/mis-documentos', texto: 'Documentos', icono: FileText },
  { a: '/reportes', texto: 'Reportes', icono: BarChart3 },
  { a: '/perfil', texto: 'Mi perfil', icono: UserRound },
]

const enlacesAdministracion: Enlace[] = [
  { a: '/admin/prestamos', texto: 'Préstamos', icono: BookMarked },
  { a: '/admin/solicitudes', texto: 'Solicitudes', icono: ListChecks },
  { a: '/admin/socios', texto: 'Socios', icono: Users },
  { a: '/admin/usuarios', texto: 'Usuarios', icono: ShieldCheck },
  { a: '/admin/auditoria', texto: 'Auditoría', icono: ScrollText },
  { a: '/admin/correo', texto: 'Cola de correo', icono: Mail },
]

function EnlaceDeNavegacion({
  enlace,
  alNavegar,
  sinLeer,
}: {
  enlace: Enlace
  alNavegar: () => void
  sinLeer?: number
}) {
  const Icono = enlace.icono

  return (
    <NavLink
      to={enlace.a}
      end={enlace.exacto}
      onClick={alNavegar}
      className={({ isActive }) =>
        cn(
          'group flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium transition',
          isActive
            ? 'bg-white/12 text-white shadow-[inset_3px_0_0_#d9a05b]'
            : 'text-stone-300 hover:bg-white/6 hover:text-white',
        )
      }
    >
      <Icono className="size-[1.15rem] shrink-0 opacity-90" />
      <span className="flex-1">{enlace.texto}</span>
      {enlace.a === '/bandeja' && sinLeer ? (
        <span className="inline-flex min-w-5 items-center justify-center rounded-full bg-[#c98745] px-1.5 py-0.5 text-[0.65rem] font-bold text-white">
          {sinLeer > 9 ? '9+' : sinLeer}
        </span>
      ) : null}
    </NavLink>
  )
}

export function DisposicionPrincipal() {
  const { usuario, salir } = useSesion()
  const navegar = useNavigate()
  const [menuAbierto, setMenuAbierto] = useState(false)

  const { data: notificaciones } = useQuery({
    queryKey: claves.notificaciones,
    queryFn: listarNotificaciones,
    refetchInterval: 60_000,
  })

  const sinLeer = notificaciones?.filter((notificacion) => !notificacion.leida).length ?? 0
  const esAdministrador = usuario?.rol === 'Administrador'

  const cerrarSesion = async () => {
    await salir()
    navegar('/ingresar', { replace: true })
  }

  const navegacion = (
    <div className="flex h-full flex-col">
      <div className="flex items-center gap-3 px-5 py-5">
        <div className="flex size-11 items-center justify-center rounded-2xl bg-[#d9a05b] text-[#16302d] shadow-inner">
          <Library className="size-6" />
        </div>
        <div className="min-w-0">
          <p className="font-serif text-lg leading-tight text-white">Biblioteca</p>
          <p className="truncate text-[0.68rem] font-semibold uppercase tracking-[0.18em] text-stone-400">
            ITLA · Programación III
          </p>
        </div>
      </div>

      <div className="flex-1 space-y-6 overflow-y-auto px-3 pb-6">
        <nav aria-label="Navegación principal" className="space-y-1">
          <p className="px-3 pb-1 pt-2 text-[0.62rem] font-bold uppercase tracking-[0.2em] text-stone-500">
            Biblioteca
          </p>
          {enlacesGenerales.map((enlace) => (
            <EnlaceDeNavegacion
              key={enlace.a}
              enlace={enlace}
              alNavegar={() => setMenuAbierto(false)}
              sinLeer={sinLeer}
            />
          ))}
        </nav>

        {esAdministrador ? (
          <nav aria-label="Administración" className="space-y-1">
            <p className="px-3 pb-1 pt-2 text-[0.62rem] font-bold uppercase tracking-[0.2em] text-stone-500">
              Administración
            </p>
            {enlacesAdministracion.map((enlace) => (
              <EnlaceDeNavegacion
                key={enlace.a}
                enlace={enlace}
                alNavegar={() => setMenuAbierto(false)}
              />
            ))}
          </nav>
        ) : null}
      </div>

      <div className="border-t border-white/10 p-3">
        <div className="flex items-center gap-3 rounded-2xl bg-white/5 p-3">
          <div className="flex size-10 shrink-0 items-center justify-center rounded-full bg-[#d9a05b] text-sm font-bold text-[#16302d]">
            {usuario ? iniciales(usuario.nombre) : '?'}
          </div>
          <div className="min-w-0 flex-1">
            <p className="truncate text-sm font-semibold text-white">{usuario?.nombre}</p>
            <p className="truncate text-[0.7rem] text-stone-400">
              {usuario?.rol === 'Administrador' ? 'Administrador' : 'Socio estándar'}
            </p>
          </div>
          <button
            type="button"
            onClick={cerrarSesion}
            className="rounded-lg p-2 text-stone-400 transition hover:bg-white/10 hover:text-white"
            aria-label="Cerrar sesión"
            title="Cerrar sesión"
          >
            <LogOut className="size-4" />
          </button>
        </div>
      </div>
    </div>
  )

  return (
    <div className="min-h-screen lg:pl-72">
      <aside className="fixed inset-y-0 left-0 z-40 hidden w-72 bg-[#16302d] lg:block">
        {navegacion}
      </aside>

      {menuAbierto ? (
        <div className="fixed inset-0 z-50 lg:hidden">
          <div
            className="absolute inset-0 bg-[#0d1f1d]/60 backdrop-blur-sm"
            onClick={() => setMenuAbierto(false)}
            aria-hidden
          />
          <aside className="animar-entrada absolute inset-y-0 left-0 w-[min(18rem,85vw)] bg-[#16302d] shadow-2xl">
            <button
              type="button"
              onClick={() => setMenuAbierto(false)}
              className="absolute right-3 top-3 rounded-lg p-2 text-stone-300 hover:bg-white/10 hover:text-white"
              aria-label="Cerrar menú"
            >
              <X className="size-5" />
            </button>
            {navegacion}
          </aside>
        </div>
      ) : null}

      <header className="sticky top-0 z-30 border-b border-stone-200/80 bg-[#f5f1e8]/85 backdrop-blur lg:hidden">
        <div className="flex items-center justify-between px-4 py-3">
          <button
            type="button"
            onClick={() => setMenuAbierto(true)}
            className="rounded-xl border border-stone-300 bg-white p-2 text-stone-700 shadow-sm"
            aria-label="Abrir menú"
          >
            <Menu className="size-5" />
          </button>
          <div className="flex items-center gap-2">
            <Library className="size-5 text-[#16302d]" />
            <span className="font-serif text-lg text-[#16302d]">Biblioteca</span>
          </div>
          <NavLink
            to="/bandeja"
            className="relative rounded-xl border border-stone-300 bg-white p-2 text-stone-700 shadow-sm"
            aria-label="Notificaciones"
          >
            <Bell className="size-5" />
            {sinLeer ? (
              <span className="absolute -right-1 -top-1 flex min-w-4 items-center justify-center rounded-full bg-[#c98745] px-1 text-[0.6rem] font-bold text-white">
                {sinLeer > 9 ? '9+' : sinLeer}
              </span>
            ) : null}
          </NavLink>
        </div>
      </header>

      <main className="mx-auto w-full max-w-[92rem] px-4 py-6 sm:px-6 sm:py-8 lg:px-10 lg:py-10">
        <Outlet />
      </main>
    </div>
  )
}
