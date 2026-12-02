import { useQuery } from '@tanstack/react-query'
import { Mail, RefreshCw } from 'lucide-react'
import { claves, consultarColaDeCorreo } from '../api/servicios'
import { ETIQUETAS_ESTADO_CORREO } from '../api/tipos'
import { Boton } from '../ui/Boton'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { Insignia } from '../ui/Insignia'
import { tonoDeCorreo } from '../ui/tonos'
import { acortarId, formatearFechaHora } from '../utils/formato'

export function PaginaColaCorreo() {
  const cola = useQuery({
    queryKey: claves.colaCorreo(20),
    queryFn: () => consultarColaDeCorreo(20),
  })

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Administración"
        titulo="Cola de correo"
        descripcion="Últimos correos encolados, del más reciente al más antiguo. Útil para recuperar enlaces de activación y códigos cuando no hay SMTP disponible."
        acciones={
          <Boton
            variante="secundario"
            tamano="sm"
            cargando={cola.isFetching}
            onClick={() => cola.refetch()}
            icono={<RefreshCw className="size-3.5" />}
          >
            Actualizar
          </Boton>
        }
      />

      <div className="flex items-start gap-3 rounded-2xl border border-sky-200 bg-sky-50 px-4 py-3 text-sm leading-6 text-sky-900">
        <Mail className="mt-0.5 size-4 shrink-0" />
        <p>
          Esta vista es de sólo lectura: no entrega correos, no cambia estados y no borra nada. El
          envío real lo hace el proceso independiente <code>Biblioteca.Correo</code>.
        </p>
      </div>

      {cola.isError ? (
        <AlertaDeError error={cola.error} onReintentar={() => cola.refetch()} />
      ) : cola.isPending ? (
        <Cargando mensaje="Cargando la cola de correo…" />
      ) : cola.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="La cola está vacía"
            descripcion="Cuando se registre una cuenta o se pida un código, el correo aparecerá aquí."
            icono={<Mail className="size-7" />}
          />
        </div>
      ) : (
        <div className="space-y-3">
          {cola.data.map((correo) => (
            <article key={correo.id} className="tarjeta overflow-hidden">
              <div className="flex flex-col gap-3 px-5 py-4 sm:flex-row sm:items-start sm:justify-between">
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <Insignia tono={tonoDeCorreo(correo.estado)} punto>
                      {ETIQUETAS_ESTADO_CORREO[correo.estado]}
                    </Insignia>
                    <span className="font-mono text-[0.68rem] text-stone-400">
                      {acortarId(correo.id)}
                    </span>
                  </div>
                  <h2 className="mt-2 font-serif text-lg leading-tight text-[#16302d]">
                    {correo.asunto}
                  </h2>
                  <p className="mt-0.5 text-sm text-stone-600">{correo.destinatario}</p>
                </div>
                <div className="shrink-0 text-left text-xs text-stone-500 sm:text-right">
                  <p>{formatearFechaHora(correo.creadoEn)}</p>
                  <p className="mt-0.5">
                    {correo.intentos} intento(s)
                    {correo.enviadoEn
                      ? ` · enviado ${formatearFechaHora(correo.enviadoEn)}`
                      : ''}
                  </p>
                </div>
              </div>

              <details className="border-t border-stone-100">
                <summary className="cursor-pointer px-5 py-3 text-xs font-semibold text-[#2d6a62] hover:bg-stone-50">
                  Ver cuerpo del correo
                </summary>
                <div className="border-t border-stone-100 bg-stone-50/70 px-5 py-4">
                  <pre className="max-h-80 overflow-auto whitespace-pre-wrap break-words rounded-xl border border-stone-200 bg-white p-3 font-mono text-xs leading-5 text-stone-700">
                    {correo.cuerpo}
                  </pre>
                  {correo.ultimoError ? (
                    <p className="mt-3 rounded-xl border border-red-200 bg-red-50 px-3 py-2 text-xs leading-5 text-red-700">
                      Último error: {correo.ultimoError}
                    </p>
                  ) : null}
                  {correo.plantilla ? (
                    <p className="mt-2 text-xs text-stone-500">
                      Plantilla: <span className="font-mono">{correo.plantilla}</span>
                      {correo.datoPlantilla ? ` · ${correo.datoPlantilla}` : ''}
                    </p>
                  ) : null}
                </div>
              </details>
            </article>
          ))}
        </div>
      )}
    </div>
  )
}
