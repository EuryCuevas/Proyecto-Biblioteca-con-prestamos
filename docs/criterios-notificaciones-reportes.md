# Criterios de aceptación — Práctica 5 (notificaciones, cola de correos y reportes)

Este archivo se escribió **antes** de delegar el motor de notificaciones. Cada criterio tiene
una condición observable, cita el requisito `RF-...` que cubre e indica **cómo comprobarlo**
sin hacer preguntas. Si una decisión de implementación cambia un criterio, se corrige primero
aquí y después en el código.

## 0. Preparación compartida por todas las comprobaciones

Desde la raíz del repositorio, con Docker Desktop levantado:

```powershell
copy .env.example .env
docker compose up -d --build
```

Datos que existen al arrancar una base vacía: `admin@biblioteca.local` / `Admin2026`
(Administrador), `demo@biblioteca.local` / `Demo2026` (Estándar y socio), recurso
`Clean Code` con ejemplares `DEMO-1` y `DEMO-2`. La siembra añade además solicitudes y
préstamos **terminados** con fechas relativas de 40 y 5 días atrás, para que los filtros de
fechas tengan datos distintos que devolver. La siembra no toca una base que ya tenga usuarios.

Helpers de PowerShell (5.1). Los cuerpos JSON se construyen con `ConvertTo-Json`: escribir
las comillas a mano produce 400.

```powershell
$base = 'http://localhost:8080'
$sa   = (Select-String -Path .env.example -Pattern '^MSSQL_SA_PASSWORD=(.*)$').Matches.Groups[1].Value.Trim()

function Iniciar([string]$correo, [string]$contrasena) {
    $cuerpo = @{ correo = $correo; contrasena = $contrasena } | ConvertTo-Json -Compress
    (Invoke-RestMethod -Uri "$base/sesion/iniciar" -Method Post -ContentType 'application/json' -Body $cuerpo).token
}
$admin = Iniciar 'admin@biblioteca.local' 'Admin2026'
$demo  = Iniciar 'demo@biblioteca.local' 'Demo2026'

function ApiGet([string]$ruta, [string]$token) {
    Invoke-RestMethod -Uri "$base$ruta" -Headers @{ Authorization = "Bearer $token" }
}
function ApiPost([string]$ruta, [string]$token, [hashtable]$cuerpo) {
    $json = if ($cuerpo) { $cuerpo | ConvertTo-Json -Compress } else { '{}' }
    Invoke-RestMethod -Uri "$base$ruta" -Method Post -ContentType 'application/json' `
        -Headers @{ Authorization = "Bearer $token" } -Body $json
}
function CodigoPost([string]$ruta, [string]$token, [hashtable]$cuerpo) {
    $json = $cuerpo | ConvertTo-Json -Compress
    try {
        [int](Invoke-WebRequest -Uri "$base$ruta" -Method Post -ContentType 'application/json' `
            -Headers @{ Authorization = "Bearer $token" } -Body $json -UseBasicParsing).StatusCode
    } catch {
        if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
    }
}
function Sql([string]$consulta) {
    docker compose exec -T db /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa `
        -P $sa -d Biblioteca -h -1 -W -Q $consulta
}
```

Convenciones de las respuestas:

- `GET /notificaciones` devuelve objetos con `id`, `tipo`, `titulo`, `cuerpo`, `leida`,
  `creadaEn` y `referenciaId`.
- Los valores de `tipo` son exactamente `solicitud.creada`, `solicitud.aprobada`,
  `solicitud.rechazada` y `prestamo.aprobado`.
- `GET /correo/cola?cantidad=N` devuelve los correos con `estado`, `intentos`, `creadoEn`,
  `enviadoEn` y `ultimoError`, además de destinatario, asunto y cuerpo.
- Los rangos de fecha son `desde` y `hasta` en formato `yyyy-MM-dd`; **ambos extremos son
  inclusivos sobre la parte de fecha**.
- El procesador de correos se ejecuta con `docker compose --profile correo run --rm enviador`.
  No publica puerto y no forma parte del arranque normal.
- El máximo de intentos de entrega es **3**, declarado en `Correo__MaximoIntentos` y en el
  README.

---

## 1. Contexto y orden de delegación

### CC-01 — Contexto completo y criterios anteriores al código (rúbrica 1.5 pts)

**Dado** un clon limpio del repositorio, **cuando** se ejecuta
`git log --oneline --reverse -- AGENTS.md docs/criterios-notificaciones-reportes.md` y
`git log --oneline --reverse -- src/Biblioteca.Notificaciones/`, **entonces** el primer commit
de los archivos de contexto/criterios es anterior al primer commit del motor de
notificaciones; `AGENTS.md` declara propósito, lenguaje y framework, comando para correr,
comando para probar, convenciones y restricciones (incluidas «no leer `.env`» y «no escribir
credenciales»); y este archivo cubre notificaciones **y** reportes.

**Cómo comprobarlo:** los tres comandos anteriores y una lectura de `AGENTS.md`. Ningún
criterio de este archivo puede decir sólo «funciona bien».

---

## 2. Notificaciones (RF-NOT-01 a 07)

### N-01 — Crear solicitud notifica sólo a los Administradores (RF-NOT-01)

**Dado** el Administrador y el Estándar sembrados con sesión válida, **cuando** `demo` ejecuta
`POST /solicitudes` con `{ "operacion": "reportes.puntualidadPorEditorial" }` y recibe el
`id` de la solicitud, **entonces** `GET /notificaciones` con `$admin` contiene una notificación
con `tipo = "solicitud.creada"` y `referenciaId = <id>`, con `leida = false`, y
`GET /notificaciones` con `$demo` **no** contiene ninguna notificación con ese
`referenciaId`.

**Cómo comprobarlo:**

```powershell
$s = ApiPost '/solicitudes' $demo @{ operacion = 'reportes.puntualidadPorEditorial' }
ApiGet '/notificaciones' $admin | Where-Object referenciaId -eq $s.id | Format-List
ApiGet '/notificaciones' $demo  | Where-Object referenciaId -eq $s.id
Sql "SELECT COUNT(*) FROM Notificacion WHERE Tipo='solicitud.creada' AND ReferenciaId='$($s.id)'"
```

El `COUNT` debe ser igual a `Sql "SELECT COUNT(*) FROM Usuario WHERE Rol='Administrador' AND Activo=1"`.

### N-02 — Aprobar solicitud notifica al solicitante (RF-NOT-02)

**Dado** una solicitud creada por `demo` y pendiente, **cuando** el Administrador ejecuta
`POST /solicitudes/aprobar` con `{ "solicitudId": "<id>" }`, **entonces** `GET
/notificaciones` con `$demo` contiene una notificación con `tipo = "solicitud.aprobada"`,
`referenciaId = <id>` y un `cuerpo` que indica el resultado aprobado; el Administrador no
recibe esa notificación.

**Cómo comprobarlo:** `ApiPost '/solicitudes/aprobar' $admin @{ solicitudId = $s.id }`,
después `ApiGet '/notificaciones' $demo | Where-Object referenciaId -eq $s.id`, y
`Sql "SELECT COUNT(*) FROM Notificacion WHERE Tipo='solicitud.aprobada' AND ReferenciaId='$($s.id)' AND UsuarioId=(SELECT Id FROM Usuario WHERE Correo='demo@biblioteca.local')"` → `1`.

### N-03 — Rechazar solicitud incluye el motivo (RF-NOT-02)

**Dado** otra solicitud pendiente de `demo`, **cuando** el Administrador ejecuta
`POST /solicitudes/rechazar` con `{ "solicitudId": "<id>", "motivo": "Cupo insuficiente" }`,
**entonces** la notificación de `demo` tiene `tipo = "solicitud.rechazada"` y su `cuerpo`
contiene literalmente `Cupo insuficiente` junto con el resultado rechazado.

**Cómo comprobarlo:** `ApiGet '/notificaciones' $demo | Where-Object tipo -eq 'solicitud.rechazada' | Select-Object -First 1 cuerpo`.

### N-04 — Evento del negocio: préstamo aprobado (RF-NOT-03)

**Dado** un socio con sesión válida y un ejemplar libre (`DEMO-1` o `DEMO-2`), **cuando** el
socio solicita el préstamo con `POST /prestamos/solicitar` y el Administrador lo aprueba con
`POST /prestamos/aprobar`, **entonces** el socio recibe una notificación
`prestamo.aprobado` con `referenciaId` igual al `id` del préstamo y un correo encolado a su
dirección.

**Cómo comprobarlo:** ejecutar esos dos pasos siguiendo la sección «Notificaciones» del README
y buscar `ApiGet '/notificaciones' $demo | Where-Object tipo -eq 'prestamo.aprobado'`.
El README debe poder reproducirlo desde una base recién sembrada, sin clave de la API de
tasas.

### N-05 — Consulta propia y distinción de leídas (RF-NOT-04)

**Dado** notificaciones para ambos usuarios, **cuando** cada uno consulta
`GET /notificaciones`, **entonces** cada lista contiene **sólo** notificaciones cuyo
`UsuarioId` es el suyo (comprobable en SQL) y el campo `leida` distingue `true` de `false`
después de marcar una como leída.

**Cómo comprobarlo:**

```powershell
ApiGet '/notificaciones' $admin | Select-Object id, tipo, leida
ApiGet '/notificaciones' $demo  | Select-Object id, tipo, leida
Sql "SELECT UsuarioId, COUNT(*) FROM Notificacion GROUP BY UsuarioId"
```

No debe aparecer en la lista de `$demo` ningún `id` devuelto a `$admin`.

### N-06 — Marcar como leída: propia sí, ajena no (RF-NOT-05)

**Dado** una notificación de `demo` y una de `admin`, **cuando** `demo` ejecuta
`POST /notificaciones/{id}/leer` sobre la suya, **entonces** responde 204/200 y `leida` pasa a
`true`; **cuando** intenta marcar la notificación cuyo `id` pertenece a `admin`, **entonces**
responde `403` o `404` y la fila sigue con `leida = false`.

**Cómo comprobarlo:**

```powershell
$mia = (ApiGet '/notificaciones' $demo | Where-Object leida -eq $false | Select-Object -First 1).id
$ajena = (ApiGet '/notificaciones' $admin | Select-Object -First 1).id
CodigoPost "/notificaciones/$mia/leer" $demo @{}
CodigoPost "/notificaciones/$ajena/leer" $demo @{}
Sql "SELECT Id, Leida FROM Notificacion WHERE Id IN ('$mia','$ajena')"
```

### N-07 — Doble canal interno + correo (RF-NOT-06)

**Dado** el correo activo (valor por defecto), **cuando** ocurre cualquiera de los eventos
N-01 a N-04, **entonces** existe la fila interna en `Notificacion` **y** exactamente una fila
en `CorreoEnCola` con `Destinatario` igual al correo del destinatario y un `Asunto` que
identifica el evento.

**Cómo comprobarlo:** para el `id` de la solicitud de N-01:

```powershell
Sql "SELECT COUNT(*) FROM Notificacion WHERE Tipo='solicitud.creada' AND ReferenciaId='$($s.id)'"
Sql "SELECT COUNT(*) FROM CorreoEnCola WHERE Destinatario='admin@biblioteca.local' AND Asunto LIKE '%solicitud%'"
```

Ambos `COUNT` son al menos 1 y no aparece duplicado por el mismo evento.

### N-08 — Desactivar canal de correo (RF-NOT-07)

**Dado** `demo` con el canal de correo activo, **cuando** ejecuta
`POST /notificaciones/correo/desactivar`, **entonces** responde 204/200 y la preferencia
queda `CorreoActivo = 0`; al provocar después un evento dirigido a `demo` (por ejemplo
aprobar una solicitud suya), **entonces** aparece la notificación interna y **no** se encola
ningún correo nuevo para `demo`. Al ejecutar `POST /notificaciones/correo/activar` el canal
vuelve a quedar `1` y el siguiente evento vuelve a encolar correo.

**Cómo comprobarlo:**

```powershell
$antes = [int](Sql "SELECT COUNT(*) FROM CorreoEnCola WHERE Destinatario='demo@biblioteca.local'")[0]
CodigoPost '/notificaciones/correo/desactivar' $demo @{}
# provocar N-02 o N-04 para demo
$despues = [int](Sql "SELECT COUNT(*) FROM CorreoEnCola WHERE Destinatario='demo@biblioteca.local'")[0]
Sql "SELECT CorreoActivo FROM PreferenciaDeNotificacion WHERE UsuarioId=(SELECT Id FROM Usuario WHERE Correo='demo@biblioteca.local')"
```

`antes` = `despues`, `CorreoActivo = 0`, y la notificación interna sí existe. Restaurar con
`/notificaciones/correo/activar` al terminar.

### N-09 — Destinatario inválido no rompe la operación (RF-NOT-06, RD-07)

**Dado** un usuario con un correo mal formado en la base, **cuando** se publica una
notificación para él, **entonces** `IEncolaCorreo` rechaza el destino con el código estable
`correo.destinatarioInvalido` (nunca con `ArgumentException`), la fila interna de
`Notificacion` se guarda igual y la operación que originó el evento no falla por culpa del
canal de correo.

**Cómo comprobarlo:** pruebas unitarias con un `IEncolaCorreo` falso que lanza ese
`ExcepcionDominio` y con el `EncolaCorreo` real sobre un contexto InMemory.

### N-10 — Publicar dos veces el mismo evento no duplica (RF-NOT-06)

**Dado** un evento con `ReferenciaId`, **cuando** se publica dos veces con el mismo
`(DestinatarioId, Tipo, ReferenciaId)`, **entonces** existe una sola fila en `Notificacion` y
una sola fila en `CorreoEnCola`. La idempotencia se aplica sólo cuando hay `ReferenciaId`;
los eventos sin referencia siguen publicándose cada vez.

**Cómo comprobarlo:** prueba unitaria que publica dos veces el mismo
`DatosDeNotificacion` y cuenta filas en la bandeja y llamadas al encolador.

---

## 3. Cola de correos (RF-NOT-08 a 13)

### Q-01 — Encolar no envía dentro de la operación (RF-NOT-08)

**Dado** `Correo__Host=127.0.0.1` y `Correo__Puerto=9` en `.env` (ningún SMTP escuchando) y la
API recreada con `docker compose up -d --force-recreate api`, **cuando** se registra un
usuario nuevo siguiendo el README, **entonces** el registro termina con 202 y su correo de
activación queda como fila `Pendiente` en `CorreoEnCola`.

**Cómo comprobarlo:** `GET /correo/cola?cantidad=50` con `$admin` y buscar el correo del
usuario nuevo; `Sql "SELECT Estado, Intentos FROM CorreoEnCola WHERE Destinatario='<correo nuevo>'"` → `Pendiente`, `0`.

### Q-02 — Proceso independiente (RF-NOT-09)

**Dado** un correo `Pendiente`, **cuando** se ejecuta
`docker compose --profile correo run --rm enviador` **sin repetir** la operación que lo creó,
**entonces** el correo pasa a `Enviado` con `enviadoEn` no nulo (con SMTP disponible) o
aumenta `intentos` y conserva `ultimoError` (con SMTP apagado).

**Cómo comprobarlo:** ejecutar el comando y repetir
`Sql "SELECT Estado, Intentos, FechaEnvio, UltimoError FROM CorreoEnCola WHERE Id='<id>'"`.

### Q-03 — Reintentos limitados y estado fallido (RF-NOT-10)

**Dado** SMTP apagado y `Correo__MaximoIntentos=3`, **cuando** se ejecuta el procesador tres
veces sobre el mismo correo pendiente, **entonces** la tercera ejecución deja la fila en
`Fallido` con `intentos = 3` y `ultimoError` no vacío; una cuarta ejecución **no** la toca:
sigue `Fallido` con `intentos = 3`.

**Cómo comprobarlo:**

```powershell
1..4 | ForEach-Object {
    docker compose --profile correo run --rm enviador
    Sql "SELECT Estado, Intentos, UltimoError FROM CorreoEnCola WHERE Id='<id>'"
}
```

El README declara el máximo (`3`) y cómo provocar el fallo. La fila no desaparece.

### Q-04 — Estado, intentos, fechas y último error visibles (RF-NOT-11)

**Dado** correos en los tres estados, **cuando** el Administrador consulta
`GET /correo/cola?cantidad=50`, **entonces** ve `estado` (`Pendiente`, `Enviado` o `Fallido`),
`intentos`, `creadoEn`, `enviadoEn` y `ultimoError` de cada uno; **cuando** un Estándar
intenta la misma consulta, **entonces** recibe `403` y ningún cuerpo con correos.

**Cómo comprobarlo:** `ApiGet '/correo/cola?cantidad=50' $admin | Format-Table` y
`CodigoPost '/correo/cola?cantidad=50' $demo @{}` → 403 (o `Invoke-WebRequest -Method Get`). El endpoint
sigue siendo de **sólo lectura**: la consulta no cambia estados.

### Q-05 — Doble ejecución no duplica envíos (RF-NOT-12)

**Dado** un correo ya `Enviado`, **cuando** se ejecuta el procesador dos veces seguidas,
**entonces** `enviadoEn`, `intentos` y `estado` no cambian y no aparece una segunda fila para
el mismo evento. Con SMTP apagado y un correo `Pendiente`, dos ejecuciones producen **dos**
incrementos de `intentos` sobre **una sola** fila, nunca dos filas.

**Cómo comprobarlo:**

```powershell
$antes = Sql "SELECT Estado, Intentos, FechaEnvio FROM CorreoEnCola WHERE Id='<id>'"
docker compose --profile correo run --rm enviador
docker compose --profile correo run --rm enviador
Sql "SELECT Estado, Intentos, FechaEnvio FROM CorreoEnCola WHERE Id='<id>'"
Sql "SELECT COUNT(*) FROM CorreoEnCola WHERE Destinatario='<destinatario>' AND Asunto='<asunto>'"
```

### Q-06 — Credenciales fuera del repositorio (RF-NOT-13)

**Dado** el historial completo del repositorio, **cuando** se ejecuta
`git log --all -p`, **entonces** no aparece ninguna contraseña SMTP, ningún usuario SMTP real
ni la clave `ApiTasaDeCambio__Clave`; sólo aparecen nombres de variables en `.env.example`.

**Cómo comprobarlo:** `git log --all -p | Select-String -Pattern 'Contrasena|Password|Clave'`
y revisar que los valores sean placeholders. `AGENTS.md` prohíbe leer `.env`.

---

## 4. Reportes con agregación (RF-REP-01 a 05)

Los dos reportes exigen sesión (RD-06) y admiten Estándar y Administrador, pero el Estándar
**sólo ve sus propios registros**. Pregunta que responde el reporte de negocio: **«¿qué tan
puntuales son las devoluciones de cada editorial?»**, agrupando por `Editorial` (campo ya
existente en `Recurso`).

### R-01 — Reporte del Core por estado y período (RF-REP-01)

**Dado** solicitudes en varios estados, **cuando** el Administrador consulta
`GET /reportes/solicitudes-por-estado?desde=2026-01-01&hasta=2026-12-31`, **entonces** obtiene
filas agrupadas `{ "estado": "...", "total": N }`, una por estado presente, y **no** el
listado de solicitudes (no aparece `solicitudId` ni `solicitanteId`).

**Cómo comprobarlo:** `ApiGet '/reportes/solicitudes-por-estado?desde=2026-01-01&hasta=2026-12-31' $admin`
y comparar con `Sql "SELECT Estado, COUNT(*) FROM SolicitudPermiso GROUP BY Estado"`.

### R-02 — Reporte del negocio responde una pregunta real (RF-REP-02)

**Dado** préstamos **devueltos** en el período, **cuando** se consulta
`GET /reportes/puntualidad-por-editorial?desde=<desde>&hasta=<hasta>`, **entonces** se obtiene
por editorial `{ "editorial": "...", "total": N, "aTiempo": M, "porcentajeATiempo": P }`,
donde `aTiempo` cuenta los préstamos devueltos con `ResueltoEn <= FechaLimite`. No es un
conteo de filas: incluye el cálculo de puntualidad. `ResueltoEn` no basta: un préstamo
declarado perdido también tiene `ResueltoEn`, pero **no es una devolución**.

**Cómo comprobarlo:** `ApiGet '/reportes/puntualidad-por-editorial?desde=2026-01-01&hasta=2026-12-31' $admin`
y verificar los valores contra `Sql "SELECT r.Editorial, COUNT(*), SUM(CASE WHEN p.ResueltoEn<=p.FechaLimite THEN 1 ELSE 0 END) FROM Prestamo p JOIN Ejemplar e ON e.Id=p.EjemplarId JOIN Recurso r ON r.Id=e.RecursoId WHERE p.Estado='Devuelto' AND p.ResueltoEn IS NOT NULL AND p.FechaLimite IS NOT NULL GROUP BY r.Editorial"`. El préstamo apunta a un `Ejemplar`, y es éste el que pertenece a un `Recurso` con `Editorial`.

### R-03 — Agregación real en ambos reportes (RF-REP-03)

**Dado** los mismos datos del criterio R-01 y R-02, **cuando** se consultan ambos reportes,
**entonces** en cada uno el número de filas devueltas es **menor** que el número de registros
que resume, y la agregación se ejecuta en SQL/EF (`GROUP BY`), no en un listado que luego se
resume en la respuesta.

**Cómo comprobarlo:** comparar `@(ApiGet ...).Count` con
`[int](Sql "SELECT COUNT(*) FROM SolicitudPermiso")` y con
`[int](Sql "SELECT COUNT(*) FROM Prestamo WHERE Estado='Devuelto' AND ResueltoEn IS NOT NULL AND FechaLimite IS NOT NULL")`.

### R-04 — Un Estándar no ve datos ajenos (RF-REP-04)

**Dado** solicitudes y préstamos de varios usuarios, **cuando** `demo` consulta ambos
reportes, **entonces** sus totales coinciden exactamente con los calculados **sólo** sobre
los registros de `demo`, y son menores o iguales que los del Administrador; no aparece en la
respuesta ningún identificador de otro usuario.

**Cómo comprobarlo:**

```powershell
ApiGet '/reportes/solicitudes-por-estado?desde=2026-01-01&hasta=2026-12-31' $demo
Sql "SELECT Estado, COUNT(*) FROM SolicitudPermiso WHERE SolicitanteId=(SELECT Id FROM Usuario WHERE Correo='demo@biblioteca.local') GROUP BY Estado"
ApiGet '/reportes/puntualidad-por-editorial?desde=2026-01-01&hasta=2026-12-31' $demo
```

### R-05 — Dos rangos de fechas dan resultados distintos (RF-REP-05)

**Dado** la base sembrada (con registros de hace 40 y 5 días) y **los mismos datos**, **cuando**
se consulta cada reporte dos veces con rangos distintos, **entonces** las respuestas difieren.
Rangos de ejemplo:

```powershell
$hoy = Get-Date
$amplio  = $hoy.AddDays(-60).ToString('yyyy-MM-dd')
$semana  = $hoy.AddDays(-7).ToString('yyyy-MM-dd')
$fin     = $hoy.ToString('yyyy-MM-dd')

ApiGet "/reportes/solicitudes-por-estado?desde=$amplio&hasta=$fin" $admin
ApiGet "/reportes/solicitudes-por-estado?desde=$semana&hasta=$fin" $admin
ApiGet "/reportes/puntualidad-por-editorial?desde=$amplio&hasta=$fin" $admin
ApiGet "/reportes/puntualidad-por-editorial?desde=$semana&hasta=$fin" $admin
```

La respuesta del rango amplio incluye los registros de hace 40 días; la de la última semana
no. Ambos reportes cambian, sin que se haya tocado la base entre llamadas.

### R-06 — Un préstamo perdido no cuenta como devolución (RF-REP-02)

**Dado** un préstamo en estado `Perdido` con `ResueltoEn` y `FechaLimite` dentro del período,
**cuando** se consulta el reporte de puntualidad, **entonces** ese préstamo no aparece en
ninguna fila: ni en `Total` ni en `ATiempo`. Sólo cuentan los préstamos en estado `Devuelto`.

**Cómo comprobarlo:** prueba unitaria que siembra un préstamo perdido con offset distinto y
comprueba que el reporte no lo incluye.

---

## 5. Revisión acumulada (seis frentes)

### A-01 — Prueba de no regresión (1.5 pts)

**Dado** un clon limpio, **cuando** se copia `.env.example` a `.env` y se ejecuta
**literalmente** el comando de la sección «Contenedor» del README, **entonces** la API levanta
y siguen funcionando: registro con activación por correo vía cola; login/logout y rechazo de
un Estándar a operación de Administrador; recuperación de contraseña; crear/aprobar/rechazar
solicitudes y rechazar transiciones fuera de tabla; una operación válida del negocio y el
rechazo de su transición prohibida; y un documento subido que sobrevive a
`docker compose down` + `docker compose up -d` (sin `-v`).

**Cómo comprobarlo:** secuencias ya documentadas en el README bajo «Revisión acumulada», más
`GET /salud` → `{"estado":"ok",...}` al final. Además, ejecutar una por invocación las seis
suites de pruebas existentes y la de `Biblioteca.Api.Tests` con SQL accesible.
