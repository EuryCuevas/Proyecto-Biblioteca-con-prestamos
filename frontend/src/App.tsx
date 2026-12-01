import { Route, Routes } from 'react-router-dom'
import { DisposicionPrincipal } from './componentes/DisposicionPrincipal'
import { RutaProtegida, RutaSoloAdministrador } from './componentes/RutaProtegida'
import { PaginaActivar } from './paginas/Activar'
import { PaginaAuditoria } from './paginas/Auditoria'
import { PaginaCatalogo } from './paginas/Catalogo'
import { PaginaColaCorreo } from './paginas/ColaCorreo'
import { PaginaDocumentos } from './paginas/Documentos'
import { PaginaIngresar } from './paginas/Ingresar'
import { PaginaInicio } from './paginas/Inicio'
import { PaginaMisPrestamos } from './paginas/MisPrestamos'
import { PaginaNoEncontrada } from './paginas/NoEncontrado'
import { PaginaNotificaciones } from './paginas/Notificaciones'
import { PaginaPerfil } from './paginas/Perfil'
import { PaginaPrestamosAdmin } from './paginas/PrestamosAdmin'
import { PaginaRecuperar } from './paginas/Recuperar'
import { PaginaRegistro } from './paginas/Registro'
import { PaginaReportes } from './paginas/Reportes'
import { PaginaRestablecer } from './paginas/Restablecer'
import { PaginaSociosAdmin } from './paginas/SociosAdmin'
import { PaginaSolicitudes } from './paginas/Solicitudes'
import { PaginaSolicitudesAdmin } from './paginas/SolicitudesAdmin'
import { PaginaUsuariosAdmin } from './paginas/UsuariosAdmin'

export default function App() {
  return (
    <Routes>
      <Route path="/ingresar" element={<PaginaIngresar />} />
      <Route path="/registro" element={<PaginaRegistro />} />
      <Route path="/recuperar" element={<PaginaRecuperar />} />
      <Route path="/restablecer" element={<PaginaRestablecer />} />
      <Route path="/activar" element={<PaginaActivar />} />

      <Route element={<RutaProtegida />}>
        <Route element={<DisposicionPrincipal />}>
          <Route index element={<PaginaInicio />} />
          <Route path="/catalogo" element={<PaginaCatalogo />} />
          <Route path="/mis-prestamos" element={<PaginaMisPrestamos />} />
          <Route path="/mis-permisos" element={<PaginaSolicitudes />} />
          <Route path="/bandeja" element={<PaginaNotificaciones />} />
          <Route path="/mis-documentos" element={<PaginaDocumentos />} />
          <Route path="/reportes" element={<PaginaReportes />} />
          <Route path="/perfil" element={<PaginaPerfil />} />

          <Route element={<RutaSoloAdministrador />}>
            <Route path="/admin/prestamos" element={<PaginaPrestamosAdmin />} />
            <Route path="/admin/solicitudes" element={<PaginaSolicitudesAdmin />} />
            <Route path="/admin/socios" element={<PaginaSociosAdmin />} />
            <Route path="/admin/usuarios" element={<PaginaUsuariosAdmin />} />
            <Route path="/admin/auditoria" element={<PaginaAuditoria />} />
            <Route path="/admin/correo" element={<PaginaColaCorreo />} />
          </Route>

          <Route path="*" element={<PaginaNoEncontrada />} />
        </Route>
      </Route>
    </Routes>
  )
}
