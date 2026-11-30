# Bitácora — Asignación 3

## Qué se pidió

El enunciado de la Asignación 3 pedía auditar la Práctica 5 contra
`AGENTS.md`, `docs/criterios-notificaciones-reportes.md`, los RF-NOT, los RF-REP y las
reglas RD-02, RD-03, RD-06, RD-07, RD-08, RD-10, RD-11 y RD-12. Había que entregar al
menos tres hallazgos reproducibles (uno de notificaciones y uno de reportes), corregirlos
con un commit por hallazgo, añadir una prueba por hallazgo que fallara antes y pasara
después, dejar un único comando de pruebas, escribir esta bitácora y publicar el tag
`asignacion-3`.

En la sesión autoricé la ejecución de la auditoría y las correcciones según lo acordado;
después solicité que se completaran los pasos pendientes de la entrega. Antes, la
instrucción de la Práctica 5 era terminar lo que faltaba y verificarlo desde el contexto
del repositorio.

## Qué entregó el agente

El agente ejecutó la auditoría y las correcciones en mi repositorio. **Yo no escribí el
código a mano**; dejo constancia de la delegación para no atribuirme una autoría falsa.
El agente entregó:

1. `9fbdf` — criterios y `AGENTS.md` ampliados **antes** de tocar código: N-09, N-10 y
   R-06, además de corregir el SQL de R-02/R-03 para excluir préstamos perdidos.
2. `9f0ba` — **H-01**, destinatario inválido: `correo.destinatarioInvalido` como
   `ErrorDominio` y publicación best-effort.
3. `ede2f` — **H-02**, préstamo perdido excluido del reporte de puntualidad.
4. `909b8` — **H-03**, publicación idempotente por `(destinatario, tipo, referencia)`.
5. `scripts/probar-asignacion-3.ps1` y el cambio en `README.md`: un solo comando para
   las ocho suites sin base y, si hay entorno, también `Biblioteca.Api.Tests`.
6. `docs/evidencia-asignacion-3.md` con las salidas reales de antes/después y el sondeo
   HTTP.
7. Esta bitácora, incluida en el tag `asignacion-3`.

## Por qué pasó

Pasó porque la corrección se hizo en la causa y se dejó evidencia de los tres estados:

| Hallazgo | Antes | Después |
|---|---|---|
| H-01 | 2 pruebas fallidas: `Assert.Throws()` no encontraba `ErrorDominio` y `Assert.Null()` recibía una excepción | 2/2 correctas; suite de notificaciones 8/8 |
| H-02 | `Assert.Empty()` fallaba con `Editorial Perdida, Total = 1` | 1/1 correcta; suite de reportes 7/7 |
| H-03 | `Assert.Single()` fallaba con 2 notificaciones para el mismo evento | 1/1 correcta; suite de notificaciones 8/8 |

El comando único terminó con **170/170** pruebas sin base y el aviso explícito de que
`Biblioteca.Api.Tests` se omite sin SQL accesible desde el host. Ese mismo frente se
cubrió con la API real en contenedor: `GET /salud` respondió `200` con `estado: ok`.

Las salidas exactas están en `docs/evidencia-asignacion-3.md`. No se copió ningún valor
de `.env`.

## Corrección y qué cambias

### H-01 — Destinatario inválido (media-alta)

**Criterio incumplido:** N-09, RF-NOT-06, RF-NOT-08 y RD-07. `EncolaCorreo` lanzaba un
`ArgumentException` con texto suelto; además, `ServicioDeNotificaciones` lo propagaba
después de haber guardado la operación, dejando un estado inconsistente.

**Cambio:** `EncolaCorreo` lanza `ExcepcionDominio.Validacion` con el código estable
`correo.destinatarioInvalido`. `ServicioDeNotificaciones` captura sólo ese código y sigue
adelante: la notificación interna permanece y la operación que originó el evento no se
rompe. La prueba nueva falló antes y pasa después.

### H-02 — Préstamo perdido en el reporte (media)

**Criterio incumplido:** R-02/R-03/R-06 y RF-REP-02. El filtro usaba sólo `ResueltoEn`,
pero `DeclararPerdidoAsync` también lo llena, un préstamo perdido aparecía como
devolución.

**Cambio:** la consulta de puntualidad exige `Estado == EstadoPrestamo.Devuelto`. La
prueba nueva siembra un préstamo `Perdido` con `ResueltoEn` en offset `-05:00` y comprueba
que no aparece. La documentación y el SQL de los criterios se ajustaron primero.

### H-03 — Doble publicación (media)

**Criterio incumplido:** N-10 y RF-NOT-06. Publicar dos veces el mismo
`(DestinatarioId, Tipo, ReferenciaId)` creaba dos filas internas y dos correos.

**Cambio:** `PublicarAsync` consulta esa tripleta antes de insertar y no publica nada si
ya existe. Los eventos sin `ReferenciaId` siguen publicándose cada vez, como pedía el
criterio. La prueba nueva falló antes con 2 filas y pasa después con 1.

## Observación dejada sin corregir

`GET /correo/cola?cantidad=0` y `?cantidad=-5` responden `200` con una fila, porque
`ConsultaDeCorreo` ajusta el valor a 1. Es de baja gravedad: no modifica datos ni reglas
de negocio y el comportamiento con `101` ya respeta el tope de 100. Se documenta para no
ocultarla, pero no se incluyó entre los tres hallazgos corregidos.

## Verificación que debo repetir antes de aceptar

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\probar-asignacion-3.ps1
docker compose up -d --build
curl http://localhost:8080/salud
git tag asignacion-3
git push origin main --tags
```

El punto evaluado es el tag `asignacion-3`, no sólo el working tree.
