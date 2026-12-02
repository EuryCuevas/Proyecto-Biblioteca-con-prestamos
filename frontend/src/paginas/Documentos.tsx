import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Download, FileText, Trash2, UploadCloud } from 'lucide-react'
import { useRef, useState } from 'react'
import { descargarArchivo } from '../api/cliente'
import {
  claves,
  eliminarDocumento,
  listarDocumentos,
  rutaDeDescargaDeDocumento,
  subirDocumento,
} from '../api/servicios'
import { useAvisos } from '../ui/useAvisos'
import { Boton } from '../ui/Boton'
import { AlertaDeError, Cargando, EstadoVacio } from '../ui/Estados'
import { mensajeDeError } from '../ui/mensajes'
import { EncabezadoDePagina } from '../ui/EncabezadoDePagina'
import { formatearBytes, formatearFechaHora, nombreDeArchivoSeguro } from '../utils/formato'

export function PaginaDocumentos() {
  const clienteDeConsultas = useQueryClient()
  const { mostrar } = useAvisos()
  const entradaDeArchivo = useRef<HTMLInputElement>(null)
  const [archivo, setArchivo] = useState<File | null>(null)
  const [descargando, setDescargando] = useState<string | null>(null)

  const documentos = useQuery({
    queryKey: claves.documentos,
    queryFn: listarDocumentos,
  })

  const invalidar = () =>
    clienteDeConsultas.invalidateQueries({ queryKey: claves.documentos })

  const subida = useMutation({
    mutationFn: (seleccionado: File) => subirDocumento(seleccionado),
    onSuccess: async () => {
      mostrar('Documento subido al almacén de la biblioteca.', 'exito')
      setArchivo(null)
      if (entradaDeArchivo.current) {
        entradaDeArchivo.current.value = ''
      }
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const eliminacion = useMutation({
    mutationFn: (id: string) => eliminarDocumento(id),
    onSuccess: async () => {
      mostrar('Documento eliminado del registro y del almacén.', 'exito')
      await invalidar()
    },
    onError: (error) => mostrar(mensajeDeError(error), 'error'),
  })

  const descargar = async (id: string, nombre: string) => {
    setDescargando(id)
    try {
      const { blob, nombre: nombreDelServidor } = await descargarArchivo(
        rutaDeDescargaDeDocumento(id),
      )
      const url = URL.createObjectURL(blob)
      const enlace = document.createElement('a')
      enlace.href = url
      enlace.download = nombreDeArchivoSeguro(nombreDelServidor ?? nombre)
      document.body.appendChild(enlace)
      enlace.click()
      enlace.remove()
      URL.revokeObjectURL(url)
    } catch (error) {
      mostrar(mensajeDeError(error), 'error')
    } finally {
      setDescargando(null)
    }
  }

  return (
    <div className="space-y-6">
      <EncabezadoDePagina
        sobreTitulo="Archivos"
        titulo="Documentos"
        descripcion="Sube, descarga y elimina archivos de la biblioteca. Los documentos se guardan en el almacén persistente del servidor."
      />

      <section className="tarjeta p-5 sm:p-6">
        <div className="flex items-start gap-3">
          <span className="flex size-11 shrink-0 items-center justify-center rounded-2xl bg-emerald-50 text-emerald-700">
            <UploadCloud className="size-5" />
          </span>
          <div>
            <h2 className="font-serif text-xl text-[#16302d]">Subir un documento</h2>
            <p className="mt-1 text-sm leading-6 text-stone-600">
              Selecciona un archivo. Se guardará el nombre, el tipo, el tamaño y la fecha de
              subida junto con el contenido en disco.
            </p>
          </div>
        </div>

        <form
          className="mt-5 flex flex-col gap-3 sm:flex-row sm:items-center"
          onSubmit={(evento) => {
            evento.preventDefault()
            if (!archivo) {
              mostrar('Selecciona un archivo antes de subir.', 'error')
              return
            }
            subida.mutate(archivo)
          }}
        >
          <input
            ref={entradaDeArchivo}
            type="file"
            onChange={(evento) => setArchivo(evento.target.files?.[0] ?? null)}
            className="block w-full cursor-pointer rounded-xl border border-stone-300 bg-white text-sm text-stone-600 file:mr-4 file:border-0 file:bg-stone-100 file:px-4 file:py-2.5 file:text-sm file:font-semibold file:text-stone-700 hover:file:bg-stone-200"
            aria-label="Seleccionar documento"
          />
          <Boton
            type="submit"
            cargando={subida.isPending}
            disabled={!archivo}
            icono={<UploadCloud className="size-4" />}
            className="shrink-0"
          >
            Subir documento
          </Boton>
        </form>
      </section>

      {documentos.isError ? (
        <AlertaDeError error={documentos.error} onReintentar={() => documentos.refetch()} />
      ) : documentos.isPending ? (
        <Cargando mensaje="Cargando documentos…" />
      ) : documentos.data.length === 0 ? (
        <div className="tarjeta">
          <EstadoVacio
            titulo="Todavía no hay documentos"
            descripcion="Sube el primero con el formulario de arriba. Los archivos son visibles según tu rol."
            icono={<FileText className="size-7" />}
          />
        </div>
      ) : (
        <div className="tarjeta overflow-hidden">
          <div className="overflow-x-auto">
            <table className="tabla-biblioteca min-w-[760px]">
              <thead>
                <tr>
                  <th>Documento</th>
                  <th>Tipo</th>
                  <th>Tamaño</th>
                  <th>Subido</th>
                  <th className="text-right">Acciones</th>
                </tr>
              </thead>
              <tbody>
                {documentos.data.map((documento) => (
                  <tr key={documento.id}>
                    <td>
                      <div className="flex items-center gap-3">
                        <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-stone-100 text-stone-500">
                          <FileText className="size-4" />
                        </span>
                        <div className="min-w-0">
                          <p className="truncate font-semibold text-stone-800">
                            {documento.nombre}
                          </p>
                          <p className="font-mono text-[0.65rem] text-stone-400">
                            {documento.id.slice(0, 8)}…
                          </p>
                        </div>
                      </div>
                    </td>
                    <td className="text-xs text-stone-600">{documento.tipo || '—'}</td>
                    <td className="whitespace-nowrap text-xs">
                      {formatearBytes(documento.tamanoEnBytes)}
                    </td>
                    <td className="whitespace-nowrap text-xs">
                      {formatearFechaHora(documento.subidoEn)}
                    </td>
                    <td>
                      <div className="flex justify-end gap-2">
                        <Boton
                          variante="secundario"
                          tamano="sm"
                          cargando={descargando === documento.id}
                          onClick={() => descargar(documento.id, documento.nombre)}
                          icono={<Download className="size-3.5" />}
                        >
                          Descargar
                        </Boton>
                        <Boton
                          variante="peligro"
                          tamano="sm"
                          cargando={
                            eliminacion.isPending && eliminacion.variables === documento.id
                          }
                          onClick={() => {
                            if (
                              window.confirm(
                                `¿Eliminar “${documento.nombre}”? Esta acción no se puede deshacer.`,
                              )
                            ) {
                              eliminacion.mutate(documento.id)
                            }
                          }}
                          icono={<Trash2 className="size-3.5" />}
                        >
                          Eliminar
                        </Boton>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  )
}
