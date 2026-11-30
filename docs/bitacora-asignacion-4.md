# Bitácora de la Asignación 4 — Historial de auditoría

Esta bitácora acompaña a la entrega de la Pieza 6 (`Biblioteca.Auditoria`). Se escribió
durante el trabajo, con los aciertos y también con los errores del agente tal como
ocurrieron. Ninguna entrada de aquí contiene secretos ni valores de `.env`.

## 1. Punto de partida

- `main` y el tag `asignacion-3` estaban en `76779aef6e21090682f59e15f6ab31102f9cc918`.
  No se movieron: la Asignación 4 se construyó encima.
- El núcleo ya traía el puerto `IPublicaAuditoria`, la clase `EntradaAuditoria`, la
  operación `Operaciones.AuditoriaConsultar` y su rol Administrador. No se duplicaron.
- Decisión de diseño: las piezas 1 a 3 siguen dependiendo **sólo del puerto del núcleo**,
  nunca de `Biblioteca.Auditoria`. Los servicios existentes recibieron un parámetro
  opcional `IPublicaAuditoria? auditoria = null` y usan `AuditoriaNula.Instancia` cuando
  no se les inyecta nada. Así las pruebas anteriores conservan sus firmas.

## 2. Decisiones tomadas

1. **Una pieza nueva, no un fichero en otra pieza.** `src/Biblioteca.Auditoria` tiene su
   entidad `RegistroAuditoria`, su `AuditoriaDbContext` y su `ServicioDeAuditoria`. La
   migración vive en `src/Biblioteca.Api/Migraciones/Auditoria/` y se registró en
   `ExtensionesDeMigracion`, igual que las otras seis piezas.
2. **Vocabulario estable.** Las acciones y entidades están en
   `VocabularioDeAuditoria` (`solicitud.aprobada`, `documento.subida`,
   `usuario.rol.cambiado`, etc.). No se renombraron códigos de error publicados.
3. **Valores seguros.** `ValoresDeAuditoria` construye JSON con una lista blanca de
   claves. Ni el hash de la contraseña ni el código de recuperación pueden entrar en
   `ValorAnterior`/`ValorNuevo`. Las pruebas lo comprueban contra dos secretos distintos.
4. **Inmutabilidad en dos capas.** `AuditoriaDbContext.SavingChangesAsync` rechaza
   `Modified` y `Deleted` con `auditoria.inmutable`; el controlador sólo expone `GET`,
   sin acción de edición ni borrado.
5. **Acceso comprobado en el servicio.** `GET /auditoria` lleva
   `[RequiereOperacion(Operaciones.AuditoriaConsultar)]`, pero `ConsultarAsync` vuelve a
   decidir con `NoAutorizado("auditoria.accesoDenegado", ...)`. La regla no depende de
   que el host haya montado bien el guard.
6. **Reloj único.** Se inyectó `TimeProvider` en `ServicioDeAdministracion` y se reutilizó
   el que ya tenía `ServicioDeContrasenas`. El restablecimiento calcula un solo `ahora`
   para la operación y para su entrada de auditoría.
7. **Orden de parámetros nuevo.** `actorId` se añadió *después* de `CancellationToken`
   en las firmas de administración para no romper las llamadas posicionales existentes.

## 3. Errores reales del agente y correcciones

### Error 1 — `Biblioteca.sln` quedó mal formado al insertar el proyecto

Al añadir a mano el bloque de `Biblioteca.Auditoria` en la solución escribí el cierre como
`EndProjectGlobal`. La compilación falló con:

```text
MSB5012: Fin del archivo inesperado dentro de la sección del proyecto
"Biblioteca.Auditoria".
```

La primera corrección fue incompleta: sustituí ese cierre por `Global`, pero dejé el
proyecto sin su `EndProject`, así que la solución seguía sin abrir. La corrección definitiva
normalizó los saltos de línea y colocó `EndProject` inmediatamente antes de `Global`.
Después, `dotnet sln Biblioteca.sln add ... --solution-folder tests` añadió la suite de
pruebas sin volver a tocar el archivo a mano.

**Evidencia de la corrección:** `dotnet build Biblioteca.sln --nologo` terminó con
`0 Errores`. Ver `docs/evidencia-asignacion-4.md`.

### Error 2 — Las primeras pruebas de auditoría fallaron por tres causas

La primera ejecución de `tests/Biblioteca.Auditoria.Tests` terminó con **3 fallos de 15**.
No se cambiaron las pruebas para esconder un defecto de negocio; se corrigió lo que estaba
mal planteado:

| Síntoma | Causa real | Corrección |
|---|---|---|
| `ComprobarRegistroCompleto` rechazaba la subida de documento | El helper exigía que `ValorAnterior` empezara por `{`, pero «no había valor anterior» se representa con el literal `null` | El helper acepta JSON **o** `null`, que es lo que produce la pieza |
| La eliminación no encontraba la fecha esperada | Comparaba `DateTimeOffset.ToString("O")` contra la serialización JSON, que no escribe exactamente la misma cadena | La prueba comprueba la clave `"EliminadoEn"` y el fragmento `2026-11-29`, que es lo relevante para RF-AUD-01 |
| `ForzarRestablecimiento` reventaba en el proveedor en memoria | `EmitirCodigoAsync` usaba `ExecuteUpdateAsync`, una operación relacional que EF InMemory no soporta | Se materializan los códigos pendientes y se marca `UsadoEn` uno por uno. La regla RF-CA-10 es la misma: sigue sirviendo sólo el último código; ahora además es comprobable sin SQL |

La tercera corrección toca `ServicioDeContrasenas.cs`, que ya había sido modificado por los
enganches de auditoría. No cambia ninguna regla de las piezas 1 a 3: sustituye una
actualización masiva por actualizaciones rastreadas con el mismo `ahora`.

**Evidencia de la corrección:** la ejecución siguiente terminó con `15/15` correctas.

## 4. Verificación final

- Compilación completa de la solución: `0 Errores`.
- Suites de pieza: 10 + 45 + 20 + 18 + 53 + 8 + 9 + 7 + 15 = **185 pruebas**, todas
  correctas. `Biblioteca.Api.Tests` se omitió porque el entorno de la sesión no tiene
  las variables necesarias para SQL desde el host; su cobertura de arranque se sustituye
  con la comprobación del contenedor.
- `docker compose ps`: `api` y `db` en estado `healthy`; el único puerto publicado sigue
  siendo el `8080` de la API.
- `GET http://localhost:8080/salud`: `200` con `{"estado":"ok",...}`.
- No se ejecutó `docker compose down -v`, no se reinició la base y no se leyó `.env`.

## 5. Alcance no incluido

No se auditaron préstamos ni se añadieron reglas de negocio nuevas: el enunciado pide
permisos, documentos, roles/estado y contraseñas. Tampoco existe una operación pública
para editar o borrar el historial; la inmutabilidad es una propiedad del modelo y del
DbContext, no una convención de los controladores.
