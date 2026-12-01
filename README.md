# Biblioteca — Core + módulo de negocio

Proyecto final del curso. Contiene dos partes:

- **El Core**, compartido e idéntico para los 25 estudiantes del grupo.
- **El módulo de negocio**, en este caso **Biblioteca**: catálogo de recursos, préstamos,
  devoluciones y disponibilidad.

Prácticas entregadas sobre este repositorio:

1. **Práctica 1** — Control de acceso (Bloque 2, Semana 4).
2. **Práctica 2** — Gestión de permisos (pieza 2 del Core).
3. **Práctica 3** — Módulo de negocio completo: préstamos, devoluciones y máquina de estados.
4. **Práctica 4** — Manejador de documentos (pieza 3 del Core), contenedor con
   `docker compose`, volumen persistente y API externa de tasas de cambio.
5. **Práctica 5** — Notificaciones (doble canal interno y correo), cola de correos con
   reintentos limitados y reportes con agregación.
6. **Asignación 4** — Historial de auditoría (pieza 6 del Core): eventos inmutables,
   consulta reservada al Administrador y trazabilidad de permisos, documentos, roles y
   contraseñas.

> Para revisar el proyecto rápido: levanta la composición con un comando, abre
> `http://localhost:8080` y sigue la sección [«Contenedor»](#contenedor). La API sirve el
> cliente web en ese mismo puerto. El resto de este documento es el arranque y la
> verificación local, pieza por pieza.

---

## Índice

1. [Requisitos previos](#1-requisitos-previstos)
2. [Puesta en marcha](#2-puesta-en-marcha)
3. [Variables de entorno](#3-variables-de-entorno)
4. [Estructura del repositorio](#4-estructura-del-repositorio)
5. [Comandos habituales](#5-comandos-habituales)
6. [Cómo se comprueba cada criterio de aceptación](#6-cómo-se-comprueba-cada-criterio-de-aceptación)
7. [Dónde está cada cosa](#7-dónde-está-cada-cosa)
8. [Qué NO incluye esta práctica](#8-qué-no-incluye-esta-práctica)

- [Frontend](#frontend)
- [Contenedor](#contenedor)
- [Notificaciones](#notificaciones)
- [Reportes](#reportes)
- [Auditoría](#auditoría)
- [API externa](#api-externa)
- [Pruebas](#pruebas)

---

## 1. Requisitos previos

| Herramienta | Versión | Para qué |
|---|---|---|
| **.NET SDK** | 10.0.302 o superior | Compilar y ejecutar |
| **SQL Server** | 2022 o superior | Base de datos. Se desarrolla contra la instancia local. |
| **SQL Server Management Studio** | 20 o superior | Administrar la base a mano |
| **dotnet-ef** | 10.0.x | Sólo para crear migraciones nuevas |
| **Docker + Compose** | Engine 24+ / Compose v2+ | Sólo para el [contenedor](#contenedor). No hace falta para el resto. |

Comprobar que todo está en su sitio:

```powershell
dotnet --version
dotnet tool install --global dotnet-ef --version 10.*
```

> La herramienta `dotnet-ef` es global. Si `dotnet ef` no se reconoce, cierra y abre la
> terminal otra vez.

---

## 2. Puesta en marcha

> La vía corta para verlo corriendo es la composición: un comando, sin SQL Server local
> ni variables de sesión. Ver la sección [«Contenedor»](#contenedor). Lo que sigue es el
> arranque de desarrollo, pieza por pieza.

### Paso 1 — Definir la cadena de conexión

La aplicación **no arranca** sin la variable `ConnectionStrings__Biblioteca`. No hay valor
por defecto a propósito: si lo hubiera, bastaría con cambiar una línea para apuntar a otra
base sin darse cuenta (RD-10).

**En PowerShell, para la sesión actual:**

```powershell
$env:ConnectionStrings__Biblioteca = "Server=localhost;Database=Biblioteca;Trusted_Connection=True;TrustServerCertificate=True"
```

**Para que sea permanente** (sólo lo necesario si quieres que sobreviva al cierre de la
terminal):

```powershell
[Environment]::SetEnvironmentVariable(
    "ConnectionStrings__Biblioteca",
    "Server=localhost;Database=Biblioteca;Trusted_Connection=True;TrustServerCertificate=True",
    "User")
```

| Parte | Significado |
|---|---|
| `Server=localhost` | Instancia local. Cámbiala si usas una instancia con nombre: `Server=localhost\EURY`. |
| `Database=Biblioteca` | Nombre de la base. |
| `Trusted_Connection=True` | Autenticación de Windows: **no hay contraseña que escribir ni que versionar**. |

### Paso 2 — Crear la base de datos

Abre **SSMS** y conéctate a la instancia local. Ejecuta:

```sql
IF DB_ID('Biblioteca') IS NULL
BEGIN
    CREATE DATABASE Biblioteca;
END
```

> Si prefieres la línea de comandos:
> ```powershell
> sqlcmd -S localhost -E -Q "IF DB_ID('Biblioteca') IS NULL CREATE DATABASE Biblioteca"
> ```

### Paso 3 — Crear las tablas

**Las migraciones se aplican solas al arrancar la API.** No hace falta ejecutar nada a
mano: `Program.cs` aplica las migraciones de las siete piezas en cada arranque.

Si prefieres aplicarlas desde la consola, o si la API no está corriendo:

```powershell
dotnet ef database update --project src/Biblioteca.Api --context IdentidadDbContext
dotnet ef database update --project src/Biblioteca.Api --context CorreoDbContext
dotnet ef database update --project src/Biblioteca.Api --context BibliotecaDbContext
dotnet ef database update --project src/Biblioteca.Api --context PermisosDbContext
dotnet ef database update --project src/Biblioteca.Api --context DocumentosDbContext
dotnet ef database update --project src/Biblioteca.Api --context NotificacionesDbContext
```

### Paso 4 — Arrancar

```powershell
dotnet run --project src/Biblioteca.Api
```

Salida esperada:

```
Now listening on: http://localhost:5XXX
```

### Paso 5 — Comprobar que funciona

```powershell
Invoke-RestMethod http://localhost:5XXX/salud
```

Debe devolver el estado del servicio. Si devuelve `ok`, la aplicación leyó la
configuración, abrió la conexión, aplicó las migraciones y responde.

---

## 3. Variables de entorno

**Ningún valor secreto está en el repositorio** (RD-10, RF-NOT-13). `appsettings.json`
sólo contiene valores por defecto sin contradicción y **claves con el nombre de la
variable de entorno equivalente**, para que se sepa qué falta.

Los nombres y su propósito están también en [`.env.example`](.env.example).

| Variable | Obligatoria | Propósito |
|---|:---:|---|
| `ConnectionStrings__Biblioteca` | **Sí** | Cadena de conexión a SQL Server. Sin ella la API no arranca. |
| `Correo__Host` | No | Servidor SMTP de salida. **Vacío = el registro funciona igual**, porque el correo sólo se encola (RF-NOT-08). |
| `Correo__Puerto` | No | Puerto del servidor SMTP. Por defecto `587`. |
| `Correo__Usuario` | No | Usuario de autenticación en el servidor SMTP. |
| `Correo__Contrasena` | No | Contraseña o **contraseña de aplicación** del correo. Nunca se versiona. |
| `Correo__UsarSsl` | No | `true` para STARTTLS. Por defecto `true`. |
| `Correo__MaximoIntentos` | No | Reintentos de entrega del procesador. Por defecto **3**: al agotarlos la fila queda `Fallido` con `ultimoError` y no se reintenta (RF-NOT-10). |
| `Correo__Remitente` | No | Dirección desde la que se envía. Sin ella el emisor avisa que falta y termina con código 1. |
| `Correo__UrlBasePublica` | **Sí** | Base **absoluta** de los enlaces que van en el correo (activación y recuperación), p. ej. `https://biblioteca.ejemplo.test`. Sin ella la API no arranca. En `Development` `appsettings.Development.json` trae `http://localhost:5113`. |
| `Siembra__AdminCorreo` | No | Correo del **primer Administrador** que siembra el arranque si la base está vacía. Sin ella no se siembra y el primer Administrador se nombra sobre la base (§6.20). |
| `Siembra__AdminContrasena` | No | Su contraseña. Debe cumplir la política (RF-CA-14); si no la cumple, la siembra se omite y queda aviso en el log. |
| `Siembra__DemoCorreo` | No | Correo del **socio de demostración** (Estandar) sembrado con el Administrador. |
| `Siembra__DemoContrasena` | No | Su contraseña. Misma política. |
| `ApiTasaDeCambio__Clave` | No | Clave de la **API externa de tasas de cambio**. Sin ella o con la API caída, la multa del préstamo perdido se rechaza de forma controlada (ver [«API externa»](#api-externa)). Nunca se versiona. |
| `Documentos__RutaDeArchivos` | No | Carpeta de los archivos subidos (piezas de documentos). Por defecto `documentos`; en la composición es el volumen con nombre (RF-DOC-05). |
| `Documentos__TamanoMaximoEnBytes` | No | Límite por subida. Por defecto 25 MB. |
| `MSSQL_SA_PASSWORD` | No (sólo compose) | Contraseña del SQL Server del servicio `db` de la composición. La lee Docker Compose, no la API. |

### Cómo comprobar que una variable está definida

```powershell
$env:ConnectionStrings__Biblioteca -ne $null
$env:Correo__Host -ne $null
$env:Correo__UrlBasePublica -ne $null
```

### La base pública de los enlaces del correo

Los enlaces de activación y de recuperación **no se deducen de la petición**: se leen de
`Correo__UrlBasePublica`. Detrás de un proxy inverso el esquema y el host que ve el proceso son
los internos, y un enlace construido con ellos apuntaría a un host al que el destinatario del
correo no puede llegar. Además, el enlace se genera al **encolar** el correo, no al pulsarlo, así
que tampoco hay una petición viva de la que copiar el host.

El valor debe ser una URL absoluta (`https://…` o `http://…`). Si falta o no es válida, **la
API no arranca**: se comprueba al inicio, donde se arregla, y no más tarde con un enlace roto ya
enviado.

**Cómo dispararlo** — arranca con dos bases distintas y mira el cuerpo del correo encolado:

```powershell
$env:Correo__UrlBasePublica = "https://portal.biblioteca.test"
dotnet run --project src/Biblioteca.Api
# Registra una cuenta y mira CorreoEnCola.Cuerpo:
#   https://portal.biblioteca.test/usuarios/activar?token=...
```

Lo mismo, automáticamente (arranca la aplicación con una base distinta de la del cliente de
pruebas y comprueba que el enlace la usa):

```powershell
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~BasePublicaDelEnlace"
```

### Datos que SÍ están en el repositorio

Estos valores **no son secretos** y viven en `appsettings.json`:

| Clave | Valor | Por qué no es secreto |
|---|---|---|
| `Correo:Puerto` | `587` | Puerto estándar. |
| `Correo:UsarSsl` | `true` | Valor seguro por defecto. |
| `Correo:MinutosValidezToken` | `30` | Decisión de negocio. |
| `Correo:MinutosBloqueo` | `15` | Decisión de negocio (RF-CA-19). |
| `Correo:IntentosMaximos` | `5` | Decisión de negocio (RF-CA-19). |
| `Correo:HorasValidezSesion` | `8` | Decisión de negocio. |

`appsettings.Development.json` añade `Correo:UrlBasePublica` con `http://localhost:5113` (el
puerto del perfil `http` de `launchSettings.json`). No es un secreto: es la dirección en la que
se abre la aplicación mientras se desarrolla, y por eso vive sólo en el perfil de desarrollo.
En cualquier otro entorno se define `Correo__UrlBasePublica`.

---

## 4. Estructura del repositorio

```
Biblioteca.sln

src/
  Biblioteca.Nucleo/          Transversal: errores tipados, puertos (auditoría, correo), configuración
  Biblioteca.Identidad/       PIEZA 1 del Core. Usuario, sesión, acceso, roles, registro, contraseñas
  Biblioteca.Correo/          Cola de correo y entrega SMTP
  Biblioteca.Permisos/        PIEZA 2 del Core. Solicitudes de permiso y permisos otorgados
  Biblioteca.Documentos/      PIEZA 3 del Core. Manejador de documentos (RF-DOC-*)
  Biblioteca.Notificaciones/  Motor de bandeja y preferencia de correo (RF-NOT-01..07)
  Biblioteca.Auditoria/       PIEZA 6 del Core. Historial inmutable (RF-AUD-01..07)
  Biblioteca.Reportes/        Agregaciones por estado y por editorial (RF-REP-01..05)
  Biblioteca.Biblioteca/      MÓDULO DE NEGOCIO. Catálogo, socios, préstamos y sus relaciones
  Biblioteca.Api/             Host HTTP. Configuración, DI, migraciones, cliente de la API externa, siembra

frontend/                     Cliente React + Vite + TypeScript; en producción viaja en wwwroot
  src/api/                    Cliente HTTP, tipos y servicios de la API
  src/paginas/                Pantallas de autenticación, catálogo, préstamos, permisos y administración
  src/componentes/            Layout, protección de rutas y marco público

tools/
  Biblioteca.Correo.Enviador/ Proceso independiente que envía los correos encolados

tests/
  Biblioteca.Nucleo.Tests/      Contratos del núcleo transversal
  Biblioteca.Identidad.Tests/   Política de operaciones, guard de arranque, contraseñas, tokens
  Biblioteca.Permisos.Tests/    Máquina de estados de solicitudes (RF-GP-*)
  Biblioteca.Documentos.Tests/  Manejador de documentos sin levantar la aplicación (RD-12)
  Biblioteca.Biblioteca.Tests/  Máquina de estados del negocio, relaciones y multa del préstamo perdido
  Biblioteca.Notificaciones.Tests/  Bandeja, doble canal y preferencia de correo (sin base)
  Biblioteca.Correo.Tests/      Cola, reclamación condicional, reintentos y estado fallido (sin base)
  Biblioteca.Reportes.Tests/    Agregaciones, ámbito del Estándar y períodos (sin base)
  Biblioteca.Auditoria.Tests/   Eventos auditados, filtros e inmutabilidad (sin base)
  Biblioteca.Api.Tests/         Arranque real contra SQL Server y flujos de extremo a extremo

docs/
  diseno-de-componentes.md    Documento de diseño de componentes (semana 2)
  maquina-de-estados.md       Estados y transiciones del módulo de negocio
```

### Regla de dependencia que se puede comprobar

El **Core no depende del módulo de negocio** (RD-03). Ningún archivo del Core importa
`Biblioteca.Biblioteca`. Para comprobarlo:

```powershell
Select-String -Path "src\Biblioteca.Nucleo\**\*.cs","src\Biblioteca.Identidad\**\*.cs","src\Biblioteca.Correo\**\*.cs" -Pattern "Biblioteca\.Biblioteca"
```

Sin resultados.

**Ninguna pieza del Core referencia a otra pieza del Core.** Se comprueba en los dos sentidos:

```powershell
Select-String -Path "src\Biblioteca.Identidad\**\*.cs" -Pattern "Biblioteca\.Correo"
Select-String -Path "src\Biblioteca.Correo\**\*.cs" -Pattern "Biblioteca\.Identidad"
Select-String -Path "src\Biblioteca.Correo\**\*.cs","src\Biblioteca.Identidad\**\*.cs" -Pattern "Biblioteca\.Biblioteca"
```

Sin resultados en ninguno de los tres. `Biblioteca.Reportes` es la excepción deliberada
fuera del Core: es una pieza de **sólo lectura** que compone los contextos de Permisos y
Biblioteca para ejecutar `GROUP BY`; no añade tablas ni reglas de negocio.

Para que `Identidad` pueda encolar un correo sin referenciar la pieza que lo entrega, el
**puerto vive en el Core**: `Biblioteca.Nucleo/Notificacion/IEncolaCorreo.cs`. La pieza
`Correo` lo implementa (`EncolaCorreo`); `Identidad` sólo lo consume. Es el mismo patrón
que el puerto de auditoría `IPublicaAuditoria`. Referenciar `Biblioteca.Correo` desde
`Biblioteca.Identidad` habría acoplado la pieza 1 al detalle de SMTP.

---

## 5. Comandos habituales

| Qué quiero | Comando |
|---|---|
| Compilar todo | `dotnet build Biblioteca.sln` |
| Ejecutar todas las suites de pieza | `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\probar-asignacion-3.ps1` |
| Ejecutar una suite (siempre una ruta) | `dotnet test tests/Biblioteca.Biblioteca.Tests` |
| Ejecutar sólo las de Identidad | `dotnet test tests/Biblioteca.Identidad.Tests` |
| Ejecutar sólo las de la máquina de estados | `dotnet test tests/Biblioteca.Biblioteca.Tests` |
| Arrancar la API | `dotnet run --project src/Biblioteca.Api` |
| Instalar el frontend | `npm ci --prefix frontend` |
| Arrancar el frontend en desarrollo | `npm run dev --prefix frontend` |
| Compilar el frontend | `npm run build --prefix frontend` |
| Revisar el frontend con el linter | `npm run lint --prefix frontend` |
| Enviar los correos pendientes (local) | `dotnet run --project tools/Biblioteca.Correo.Enviador` |
| Enviar los correos pendientes (contenedor) | `docker compose --profile correo run --rm enviador` |
| Crear una migración nueva | Ver más abajo |
| Ver el esquema en SSMS | Abrir `localhost` → base `Biblioteca` |

### Crear una migración nueva

Las migraciones viven en el host, no en las piezas (para que las piezas no dependan del
proveedor SQL Server):

```powershell
dotnet ef migrations add NombreDeLaMigracion `
  --project src/Biblioteca.Api `
  --startup-project src/Biblioteca.Api `
  --context IdentidadDbContext `
  --output-dir Migraciones/Identidad
```

Los seis contextos disponibles son `IdentidadDbContext`, `CorreoDbContext`,
`BibliotecaDbContext`, `PermisosDbContext`, `DocumentosDbContext` y
`NotificacionesDbContext`, con sus carpetas `Migraciones/<Pieza>` correspondientes.
`Biblioteca.Reportes` no añade tablas: sus consultas leen los contextos de Permisos y
Biblioteca.

---

## 6. Cómo se comprueba cada criterio de aceptación

> **Regla del curso:** lo que el README no dice, no se busca. Esta sección existe para que
> no haya que adivinar.

### 6.1 La aplicación arranca y responde

```powershell
dotnet run --project src/Biblioteca.Api
Invoke-RestMethod http://localhost:5XXX/salud
```

Devuelve el estado del servicio. Prueba de paso 5.

### 6.2 La base de datos se crea y se puebla

Abrir **SSMS** → base `Biblioteca`. Deben existir estas catorce tablas:

| Tabla | Pertenece a | Qué contiene |
|---|---|---|
| `Usuario` | Core · Identidad | Nombre, correo, hash de contraseña, rol, activo, intentos fallidos, bloqueado hasta |
| `Sesion` | Core · Identidad | Token **hasheado**, creada, expira, cerrada, motivo de cierre |
| `TokenActivacion` | Core · Identidad | Token hasheado, emitido, vence, usado |
| `CodigoRecuperacion` | Core · Identidad | Código hasheado, emitido, vence, usado |
| `CorreoEnCola` | Core · Correo | Destinatario, asunto, cuerpo, estado, intentos, creado, enviado, último error |
| `SolicitudPermiso` | Core · Permisos (pieza 2) | Solicitante, operación, estado, creada/aprobada/aplicada/rechazada, motivo rechazo |
| `Permiso` | Core · Permisos (pieza 2) | Usuario, operación, otorgadoEn, solicitudId |
| `Recurso` | Módulo de negocio | Título, autor, ISBN, editorial, año, género, activo |
| `Ejemplar` | Módulo de negocio | Copia física: código, recurso al que pertenece, ingreso, retirado |
| `Socio` | Módulo de negocio | Número de socio, usuario del Core, alta, activo, cupos |
| `Prestamo` | Módulo de negocio | Socio, ejemplar, estado, fechas |
| `Documento` | Core · Documentos (pieza 3) | Archivo lógico, dueño, borrado |
| `Notificacion` | Notificaciones (pieza 5) | Usuario, tipo, referencia, cuerpo, leída |
| `PreferenciaDeNotificacion` | Notificaciones (pieza 5) | Canal de correo activo por usuario |
| `__EFMigrationsHistory` | EF Core | Migraciones aplicadas |

Comprobación en SSMS:

```sql
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;
```

**Las tres relaciones existen como llaves foráneas de verdad** (RF-NEG-01 pide que estén
en el modelo de datos, no sólo en el diagrama):

```sql
SELECT OBJECT_NAME(parent_object_id) + '.' + name AS Llave,
       OBJECT_NAME(referenced_object_id)            AS ApuntaA
FROM sys.foreign_keys ORDER BY Llave;
```

| Llave | Apunta a | Relación |
|---|---|---|
| `FK_Ejemplar_Recurso_RecursoId` | `Recurso` | un recurso tiene N ejemplares |
| `FK_Prestamo_Socio_SocioId` | `Socio` | un socio tiene N préstamos |
| `FK_Prestamo_Ejemplar_EjemplarId` | `Ejemplar` | un ejemplar se presta N veces |

Las únicas llaves foráneas que apuntan a `Usuario` son `Sesion`, `TokenActivacion` y
`CodigoRecuperacion`: **las tres son del Core**. Ninguna tabla del módulo de negocio
apunta al Core (RD-03). Para comprobarlo:

```sql
SELECT name FROM sys.indexes WHERE is_unique = 1 AND name = 'UQ_Socio_UsuarioId';
```

Devuelve una fila. El índice es **único y sin llave foránea**: un usuario del Core es como
mucho un socio, y la unicidad la impone la base sin atar este esquema al del Core.

### 6.3 El estado se guarda como texto legible

```sql
SELECT Estado, COUNT(*) AS Total FROM Prestamo GROUP BY Estado;
```

`Estado` es `NVARCHAR(20)` con restricción `CHECK`, no un entero: el valor se lee en
SSMS sin traducir (RF-REP-03 lo necesita).

### 6.4 La sesión se guarda **hasheada**, no en claro

```sql
SELECT Id, CreadaEn, ExpiraEn, CerradaEn,
       CONVERT(VARCHAR(64), TokenHash, 2) AS TokenHashHex
FROM Sesion;
```

`TokenHash` es `BINARY(32)`: 32 bytes de SHA-256. **No hay ningún token utilizable en la
base.** La misma comprobación vale para `TokenActivacion.TokenHash` y
`CodigoRecuperacion.CodigoHash`.

### 6.5 No se puede dar de alta dos veces el mismo correo

```sql
SELECT name FROM sys.indexes
WHERE is_unique = 1 AND name LIKE 'UQ_%';
```

Deben aparecer `UQ_Usuario_Correo`, `UQ_Sesion_TokenHash`, `UQ_TokenActivacion_TokenHash` y
`UQ_CodigoRecuperacion_CodigoHash`. La unicidad la impone la base, no sólo el código
(RF-CA-01).

### 6.6 Un ejemplar no puede tener dos préstamos vivos

```sql
SELECT name, filter_definition FROM sys.indexes WHERE name = 'UX_Prestamo_EjemplarVivo';
```

El índice es único y filtrado a los estados `Solicitado` y `Activo`. Es la base de la
disponibilidad: un mismo ejemplar no puede estar prestado dos veces a la vez.

Por eso **`Ejemplar` no tiene columna «Disponible»**: la disponibilidad se deriva de los
préstamos vivos. Una bandera mantenida a mano son dos verdades que se desincronizan
en cuanto una actualización falla a mitad; derivada, hay una sola.

```powershell
dotnet test tests/Biblioteca.Biblioteca.Tests --filter "FullyQualifiedName~RelacionesDelModelo"
```

Las 13 pruebas de `RelacionesDelModeloTests` verifican las tres relaciones, que
`Socio.UsuarioId` es único sin llave foránea, que `Ejemplar` no tiene columna de
disponibilidad y que `UX_Prestamo_EjemplarVivo` sigue siendo único y filtrado.

### 6.7 El estado del préstamo sólo puede ser uno de los cinco

```sql
SELECT name, definition FROM sys.check_constraints;
```

Debe existir `CK_Prestamo_Estado` con los cinco valores. La restricción vive en la base,
así que ningún camino puede dejar un estado fuera de la máquina.

### 6.8 Las fechas se guardan en UTC (RD-11)

```sql
SELECT name, system_type_name, scale FROM sys.columns
WHERE name LIKE '%En' OR name LIKE 'Vence%';
```

Todas `datetime2`. Los valores se escriben en UTC y se convierten al presentarlos.

### 6.9 No hay secretos en el repositorio

**Comprobación 1 — la cadena de conexión no está en ningún archivo versionado:**

```powershell
git grep -n "Server=" -- src
```

Sin resultados. La cadena de conexión sólo existe en la variable de entorno
`ConnectionStrings__Biblioteca`.

**Comprobación 2 — `appsettings.json` sólo contiene claves, no valores:**

```powershell
Get-Content src/Biblioteca.Api/appsettings.json | Select-String "Server="
```

Sin resultados. Cada clave sensible aparece como comentario con el nombre de su variable
de entorno, nunca con su valor.

**Comprobación 3 — los archivos de secretos no están versionados:**

```powershell
git ls-files | Select-String -Pattern "\.env$|appsettings\.Local\.json|\.pfx$|\.key$"
```

Sin resultados: esos patrones están en `.gitignore` y nunca se versionan (RD-10).

**Comprobación 4 — `.env.example` trae valores de EJEMPLO, no secretos:**

```powershell
Get-Content .env.example
```

Desde la Práctica 4 la plantilla trae valores de ejemplo que hacen arrancar la composición
sin editar nada (credenciales locales de SQL Server, usuarios de siembra de demostración).
Lo que **no** trae es ningún secreto real: la clave de la API externa va como marcador
(`pegar-aqui-tu-clave-de-exchangerate-api`) y los valores de SMTP van vacíos. `.env`, la
copia con datos reales, está en `.gitignore` y nunca se versiona.

**Comprobación 5 — la clave de la API externa nunca pasó por el historial:**

```powershell
git log --all --oneline -- .env
git grep -n "exchangerate-api.com/v6/" -- src
```

Sin resultados: la clave viaja por la variable `ApiTasaDeCambio__Clave`, y el único sitio
donde aparece la URL de la API es la constante del cliente — sin clave alguna.

### 6.10 La exigencia de rol de cada operación está en un solo punto (RF-CA-05)

**Este es el punto que más se revisa.** Está en:

```
src/Biblioteca.Identidad/PoliticaDeOperaciones.cs
```

Ahí se lee, en una sola tabla, qué roles puede ejecutar cada operación. Ningún otro
archivo decide eso. Para verlo:

```powershell
Select-String -Path src\Biblioteca.Identidad\PoliticaDeOperaciones.cs -Pattern "Operaciones\."
```

Y para comprobar que **ningún endpoint puede saltárselo** (una acción sin operación
declarada impide que la aplicación arranque):

```powershell
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~GuardDeOperaciones"
```

Declarar la operación es sólo la mitad; la otra mitad es **que alguien la evalúe**. El hilo
es este, y cada peldaño tiene su sitio:

```
[RequiereOperacion("usuarios.forzarRestablecimiento")]        ← la acción nombra la operación
        ↓
Program.cs, política de repliego: .AddRequirements(new RequisitoDeOperacion())
        ↓
RequisitoDeOperacionHandler: lee la operación de los metadatos de la acción
        ↓
PoliticaDeOperaciones.RolesDe(operación)                     ← quién puede, en un solo punto
```

El requisito va en la **política de repliego** y no en cada acción, así que el handler se
ejecuta en todas las que no son `[AllowAnonymous]` sin que ningún controlador tenga que
acordarse de pedirlo. Para verlo:

```powershell
Select-String -Path src\Biblioteca.Api\Program.cs -Pattern "AddRequirements"
```

Y el extremo que de verdad importa —un Estándar contra un endpoint de Administrador, con la
petición escrita a mano— está en `RecuperacionDeContrasenaTests` (§6.14) y, con las cuatro
operaciones de administración barreadas de una vez, en `AdministracionDeUsuariosTests` (§6.20):

```powershell
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~Un_estandar_recibe_403"
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~Un_estandar_recibe_403_en_cada"
```

> Esa prueba existe porque este requisito fallaba. `RequisitoDeOperacionHandler` estaba
> registrado en el contenedor y **no lo invocaba nadie**: ASP.NET Core sólo evalúa un handler
> si alguna política le pide su requisito, y ninguna lo pedía. La política de repliego sólo
> exigía estar autenticado, de modo que la exigencia de rol no se comprobaba en ninguna
> petición y cualquier credencial válida llegaba a cualquier endpoint. El guard de arranque,
> la tabla de la política y el barrido de pruebas eran correctos; faltaba el cable entre
> ellos. Lo destapó `POST /usuarios/restablecer-contrasena`, la primera llamada
> de extremo a extremo que hace un Estándar sobre un endpoint reservado al Administrador.

### 6.11 Registrar y activar una cuenta, de extremo a extremo (RF-CA-01, 02, 14, 15, 16, 17)

Los seis criterios se comprueba con la misma secuencia, que es exactamente lo que hace el
enunciado: registrar con un correo propio, abrir el enlace recibido y comprobar que la
cuenta pasa a estar activa.

```powershell
$base   = "http://localhost:5XXX"
$correo = "yo@ejemplo.com"
$cuerpo = @{ nombre = "Yo Mismo"; correo = $correo; contrasena = "Biblioteca2026" } | ConvertTo-Json

# 1. Registrar la cuenta.
Invoke-RestMethod "$base/usuarios/registro" -Method Post -ContentType "application/json" -Body $cuerpo
# Respuesta: 202  {"mensaje":"Cuenta registrada. Revisa tu correo para activarla."}
```

```sql
-- La cuenta existe pero está INACTIVA (RF-CA-15) y la contraseña NO está en claro (RF-CA-02).
SELECT Correo, Activo, PasswordHash
FROM Usuario WHERE Correo = 'yo@ejemplo.com';
-- Activo = 0. PasswordHash no contiene 'Biblioteca2026'.
-- Dos usuarios con la misma contraseña tienen PasswordHash DISTINTO: eso es la sal por usuario.

-- El correo quedó encolado, con el enlace (RF-NOT-08).
SELECT Destinatario, Estado, Cuerpo
FROM CorreoEnCola WHERE Destinatario = 'yo@ejemplo.com';
-- Estado = Pendiente. En Cuerpo aparece: <base>/usuarios/activar?token=...
--   <base> es Correo__UrlBasePublica (§3); en desarrollo, http://localhost:5113.
```

```powershell
# 2. Abrir el enlace: copiar el token del paso anterior (RF-CA-16).
Invoke-RestMethod "$base/usuarios/activar?token=<TOKEN>"
# Respuesta: 200  {"mensaje":"Cuenta activada. Ya puedes iniciar sesión."}
# SELECT Activo FROM Usuario WHERE Correo = 'yo@ejemplo.com';  ->  1

# 3. El enlace NO sirve una segunda vez, y el estado NO cambia (RF-CA-16).
Invoke-RestMethod "$base/usuarios/activar?token=<TOKEN>"
# Respuesta: 422  {"title":"El enlace ya se usó o ha vencido. Pide uno nuevo."}
# Activo sigue en 1: un rechazo no desactiva lo que ya estaba activo.

# 4. Un token inventado se rechaza igual (404) que uno caducado: no se puede
#    deducir qué enlaces existieron (RF-CA-16).
Invoke-RestMethod "$base/usuarios/activar?token=inventado"
```

```powershell
# 5. El correo es único (RF-CA-01). Segundo registro con el mismo correo -> 409.
Invoke-RestMethod "$base/usuarios/registro" -Method Post -ContentType "application/json" -Body $cuerpo

# El mismo correo con MAYÚSCULAS también es el mismo correo -> 409:
Invoke-RestMethod "$base/usuarios/registro" -Method Post -ContentType "application/json" `
  -Body (@{ nombre = "Otro"; correo = "YO@EJEMPLO.COM"; contrasena = "Biblioteca2026" } | ConvertTo-Json)

# 6. La política de contraseña (RF-CA-14) se rechaza con 400 y su motivo, y NO deja
#    usuario a medias. Las tres formas de incumplirla:
#    "solosletras"  -> 400 "La contraseña debe combinar letras y números."
#    "12345678"     -> 400 "La contraseña debe combinar letras y números."
#    "corta1"       -> 400 "La contraseña debe tener al menos 8 caracteres."
Invoke-RestMethod "$base/usuarios/registro" -Method Post -ContentType "application/json" `
  -Body (@{ nombre = "Yo"; correo = "otro@ejemplo.com"; contrasena = "solosletras" } | ConvertTo-Json)

# 7. Un correo mal formado se rechaza con 400, no con un error de servidor (RD-07).
Invoke-RestMethod "$base/usuarios/registro" -Method Post -ContentType "application/json" `
  -Body (@{ nombre = "Yo"; correo = "no-es-un-correo"; contrasena = "Biblioteca2026" } | ConvertTo-Json)
```

```powershell
# 8. El reenvío NO revela qué correos están registrados (RF-CA-17).
#    Registra primero otro usuario sin activar para tener los dos casos.
$reenvio = { param($c) Invoke-RestMethod "$base/usuarios/reenviar-activacion" `
               -Method Post -ContentType "application/json" -Body (@{ correo = $c } | ConvertTo-Json) }

& $reenvio "yo@ejemplo.com"          # -> 202, cuerpo: "Si el correo está registrado y la cuenta
& $reenvio "nadie@ejemplo.com"       # -> 202, cuerpo: INACCIÓN, y la cuenta queda inactiva...
```

Los dos `202` devuelven **el mismo cuerpo, byte a byte**, y en ambos casos se encola un
correo nuevo. Además, el reenvío **invalida el enlace anterior**: el token viejo pasa a
`UsadoEn` y ya no activa nada (→ `422`).

```powershell
# 9. Todo lo anterior, automáticamente:
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~RegistroYActivacion"
# 19 pruebas. No simulan nada: hablan HTTP contra la aplicación real y comprueban lo que
# queda en Usuario, en TokenActivacion y en CorreoEnCola.
```

### 6.12 La máquina de estados del negocio es correcta (RF-NEG-03/04/05)

```powershell
dotnet test tests/Biblioteca.Biblioteca.Tests
```

Las 19 pruebas verifican el número de estados, los terminales, las transiciones
prohibidas y que ninguna transición esté a la vez permitida y prohibida.

La tabla completa, con el diagrama, está en [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md).

### 6.13 Iniciar sesión, consultar la identidad y cerrar sesión (RF-CA-03, 07, 18, 19)

Tres endpoints, y son los tres que exige el enunciado para esta funcionalidad:

| Método | Ruta | ¿Exige sesión? | Criterio |
|---|---|---|---|
| `POST` | `/sesion/iniciar` | No | RF-CA-03, RF-CA-15, RF-CA-19 |
| `GET` | `/sesion/yo` | Sí | RF-CA-07 |
| `POST` | `/sesion/cerrar` | Sí | RF-CA-18 |

Arranca la API y ten a mano un usuario **activado** (la sección «Registrar y activar una
cuenta, de extremo a extremo» explica cómo conseguirlo). En lo que sigue, `$clave` es la
contraseña con la que lo activaste.

#### a) Credenciales correctas abren sesión (RF-CA-03)

```powershell
$api = "http://localhost:5XXX"
$sesion = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com"; contrasena = $clave } | ConvertTo-Json)

$sesion.token        # credencial de sesión, en claro
$sesion.usuario.rol  # "Estandar"
```

La credencial también viene en la cabecera `Authorization: Bearer <token>` de la misma
respuesta. **En la base sólo queda su SHA-256**:

```sql
SELECT CONVERT(VARCHAR(64), TokenHash, 2) AS TokenHashHex, CerradaEn FROM Sesion;
```

`TokenHash` es `BINARY(32)` y el valor en claro no aparece en ninguna fila.

#### b) Credenciales incorrectas se rechazan **sin revelar cuál de los dos datos falló** (RF-CA-03)

Ésta es la comprobación literal que pide el enunciado. Los dos rechazos tienen que ser
**idénticos byte a byte**:

```powershell
$malClave = Invoke-WebRequest "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com"; contrasena = "ClaveEquivocada9" } | ConvertTo-Json) `
    -SkipHttpErrorCheck

$sinCorreo = Invoke-WebRequest "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "nadie@example.com"; contrasena = $clave } | ConvertTo-Json) `
    -SkipHttpErrorCheck

$malClave.StatusCode                      # 401
$malClave.Content -eq $sinCorreo.Content   # True
```

El mensaje es siempre `Correo o contraseña incorrectos.` Un correo **mal formado** tampoco
produce un error distinto: se rechaza con ese mismo mensaje.

> **Por qué 401 y no 403.** 403 significa «sé quién eres pero no puedes», que es lo que
> corresponde a un rol insuficiente. Una contraseña mal escrita es «no sé quién eres».
> Por eso el núcleo distingue `TipoError.NoAutenticado` (401, con su cabecera
> `WWW-Authenticate`) de `TipoError.NoAutorizado` (403).

#### c) Consulta del usuario autenticado y su rol (RF-CA-07)

```powershell
Invoke-RestMethod "$api/sesion/yo" -Headers @{ Authorization = "Bearer $($sesion.token)" }
```

Devuelve `id`, `nombre`, `correo`, `rol` y `activo`. Sin sesión válida **se rechaza**:

```powershell
Invoke-WebRequest "$api/sesion/yo" -SkipHttpErrorCheck | Select-Object StatusCode  # 401
```

#### d) Cierre de sesión: la credencial cerrada deja de servir (RF-CA-18)

```powershell
$cabecera = @{ Authorization = "Bearer $($sesion.token)" }

Invoke-WebRequest "$api/sesion/cerrar" -Method Post -Headers $cabecera -SkipHttpErrorCheck |
    Select-Object StatusCode                                                      # 204

# La MISMA credencial, usada otra vez:
Invoke-WebRequest "$api/sesion/yo" -Headers $cabecera -SkipHttpErrorCheck |
    Select-Object StatusCode                                                      # 401
```

Y en la base, la fila queda marcada como cerrada (esto es lo que invalida la credencial):

```sql
SELECT CerradaEn, MotivoCierre FROM Sesion ORDER BY CreadaEn DESC;
```

#### e) Bloqueo tras cinco intentos fallidos consecutivos (RF-CA-19)

```powershell
1..5 | ForEach-Object {
    Invoke-WebRequest "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
        -Body (@{ correo = "ana@example.com"; contrasena = "ClaveEquivocada9" } | ConvertTo-Json) `
        -SkipHttpErrorCheck | Out-Null
}

# El sexto intento, con la contraseña CORRECTA, también se rechaza:
Invoke-WebRequest "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com"; contrasena = $clave } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode                                  # 401
```

Los cinco intentos fallidos responden `Correo o contraseña incorrectos.`; a partir del
sexto, el mensaje pasa a ser `Cuenta bloqueada por intentos fallidos. Inténtalo de nuevo
a las HH:mm (UTC).` El estado queda así:

```sql
SELECT Correo, Activo, IntentosFallidos, BloqueadoHasta FROM Usuario;
```

| `IntentosFallidos` | `BloqueadoHasta` | Qué significa |
|---|---|---|
| 0 | `NULL` | Sin historial. Un inicio de sesión correcto lo deja aquí. |
| 1 a 4 | `NULL` | Todavía quedan intentos. |
| 5 | una fecha | Bloqueada 15 minutos (`OpcionesCorreo:MinutosBloqueo`). |

Cuando el bloqueo **vence**, el contador vuelve a cero: si no, un solo fallo posterior
volvería a bloquear la cuenta y el usuario nunca podría entrar. Para verlo sin esperar
15 minutos:

```sql
UPDATE Usuario SET BloqueadoHasta = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Correo = 'ana@example.com';
```

Con el bloqueo ya vencido, la contraseña correcta entra y el contador queda a cero:

```powershell
Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com"; contrasena = $clave } | ConvertTo-Json) |
    Select-Object -ExpandProperty usuario
```

Y un fallo posterior **no** vuelve a bloquear la cuenta: quedan cinco intentos nuevos.

> **Una tensión que conviene conocer.** RF-CA-03 pide no revelar cuál de los dos datos
> falló, y RF-CA-19 pide decir que la cuenta está bloqueada. Son contradictorias: el
> mensaje de bloqueo sólo existe si la cuenta existe. Aquí se cumplen las dos, y se
> acepta que el bloqueo revele la existencia de la cuenta — es lo que el enunciado pide
> literalmente. Donde sí se cierra la enumeración es en RF-CA-15: el mensaje «la cuenta
> no está activa» **sólo** aparece si la contraseña es correcta.

```powershell
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~SesionTests"
```

Las 21 pruebas cubren los cinco puntos de arriba de extremo a extremo: no se simula nada,
se habla HTTP contra la aplicación real y se comprueba la base.

### 6.14 Recuperar la contraseña, restablecerla y cambiarla (RF-CA-09, 10, 11, 12, 13, 22)

Seis criterios, cinco endpoints:

| Método | Ruta | ¿Exige sesión? | Criterio |
|---|---|---|---|
| `POST` | `/contrasenas/recuperacion` | No | RF-CA-09, RF-CA-10 |
| `GET` | `/contrasenas/recuperacion?codigo=…` | No | RF-CA-10 |
| `POST` | `/contrasenas/restablecer` | No | RF-CA-10, RF-CA-11, RF-CA-12 |
| `POST` | `/contrasenas/propia` | Sí | RF-CA-22 (+ RF-CA-14, RF-CA-12) |
| `POST` | `/usuarios/restablecer-contrasena` | Sí, sólo Administrador | RF-CA-13 |

Arranca la API y ten a mano un usuario **activado** (§6.11 lo explica). En lo que sigue
`$clave` es su contraseña, y `$usuarioId` su identificador:

```powershell
$api = "http://localhost:5XXX"
$usuarioId = (Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com"; contrasena = $clave } | ConvertTo-Json)).usuario.id
```

#### a) Pedir el código no revela qué correos están registrados (RF-CA-09)

Ésta es la comprobación literal que pide el enunciado. Las tres respuestas tienen que ser
**idénticas byte a byte**:

```powershell
$existe = Invoke-WebRequest "$api/contrasenas/recuperacion" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com" } | ConvertTo-Json)

$noExiste = Invoke-WebRequest "$api/contrasenas/recuperacion" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "nadie@example.com" } | ConvertTo-Json)

$malFormado = Invoke-WebRequest "$api/contrasenas/recuperacion" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "esto-no-es-un-correo" } | ConvertTo-Json)

$existe.StatusCode                        # 202
$existe.Content -eq $noExiste.Content     # True
$existe.Content -eq $malFormado.Content   # True
```

Y **nada se encola para quien no existe**: encolarle un correo a una dirección no registrada
sería una fuga en sí misma, peor que la que se quería evitar.

```sql
SELECT Destinatario, Estado, Intentos, FechaEnvio FROM CorreoEnCola
WHERE Destinatario IN ('ana@example.com', 'nadie@example.com') ORDER BY CreadoEn DESC;
```

Sólo puede aparecer `ana@example.com`, con `Estado = 'Pendiente'`, `Intentos = 0` y
`FechaEnvio = NULL`: el correo **sale por la cola, no por SMTP** (RF-NOT-08). Repite el paso
con el SMTP apagado y funciona igual (§6.15).

Para sacar el código, léelo del correo encolado:

```sql
SELECT TOP 1 Cuerpo FROM CorreoEnCola
WHERE Destinatario = 'ana@example.com' ORDER BY CreadoEn DESC;
```

El valor que va detrás de `?codigo=` en el enlace es `$codigo`; la base del enlace es
`Correo__UrlBasePublica` (§3). En la base **sólo queda su SHA-256**, nunca el valor en claro:

```sql
SELECT CONVERT(VARCHAR(64), CodigoHash, 2) AS HashHex, EmitidoEn, VenceEn, UsadoEn
FROM CodigoRecuperacion ORDER BY EmitidoEn DESC;
```

#### b) El código es de un solo uso y caduca (RF-CA-10)

**Usarlo dos veces se rechaza y la contraseña no cambia**:

```powershell
Invoke-RestMethod "$api/contrasenas/restablecer" -Method Post -ContentType "application/json" `
    -Body (@{ codigo = $codigo; contrasenaNueva = "NuevaClave2026" } | ConvertTo-Json)

Invoke-WebRequest "$api/contrasenas/restablecer" -Method Post -ContentType "application/json" `
    -Body (@{ codigo = $codigo; contrasenaNueva = "OtraClave2026" } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 422
```

Un código **caducado** se rechaza igual, con el mismo 422 y sin tocar la contraseña. Para
verlo sin esperar los 30 minutos, adelanta el vencimiento:

```sql
UPDATE CodigoRecuperacion SET VenceEn = DATEADD(minute, -1, SYSDATETIMEOFFSET());
```

> **Pedir la recuperación dos veces invalida el código anterior**: sólo el último emitido
> sirve. Y `GET /contrasenas/recuperacion?codigo=…`, que es la ruta a la que apunta el enlace
> del correo, **comprueba** el código sin gastarlo — para poder responder al enlace sin
> consumir lo que el usuario aún tiene que usar.

#### c) La contraseña nueva se guarda hasheada y la anterior deja de servir (RF-CA-11)

```sql
SELECT Correo, PasswordHash, PasswordCambiadoEn FROM Usuario WHERE Correo = 'ana@example.com';
```

`PasswordHash` no contiene `NuevaClave2026` en ningún sitio. Con la nueva se entra; con la
antigua, `POST /sesion/iniciar` responde 401.

#### d) Las sesiones abiertas antes del cambio dejan de servir (RF-CA-12)

Ésta es la parte que más se olvida. Abre sesión **antes** de restablecer y guarda la
credencial:

```powershell
$antes = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com"; contrasena = $clave } | ConvertTo-Json)
```

Restablece la contraseña y usa **esa credencial, la de antes**:

```powershell
Invoke-WebRequest "$api/sesion/yo" -Headers @{ Authorization = "Bearer $($antes.token)" } `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 401
```

Las sesiones están en la base, no dentro de un token autocontenido, y por eso se pueden
revocar:

```sql
SELECT CerradaEn, MotivoCierre FROM Sesion WHERE CerradaEn IS NOT NULL;
```

> **Las sesiones se cierran ANTES de guardar la contraseña nueva.** Si el proceso se cae
> entre los dos pasos, el peor desenlace es que las credenciales viejas ya no sirvan y el
> usuario tenga que entrar otra vez. Al revés, un fallo dejaría credenciales activas junto a
> una contraseña nueva, que es justo lo que RF-CA-12 viene a cerrar. Cerrar es la dirección en
> la que se falla.

#### e) Un Administrador puede forzar el restablecimiento (RF-CA-13)

```powershell
$admin = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "admin@example.com"; contrasena = $claveAdmin } | ConvertTo-Json)

Invoke-RestMethod "$api/usuarios/restablecer-contrasena" -Method Post `
    -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($admin.token)" } `
    -Body (@{ usuarioId = $usuarioId } | ConvertTo-Json)
```

La contraseña anterior deja de servir **en el acto**, y las sesiones abiertas de ese usuario
se cierran. No hay ningún estado «pendiente de restablecer»: la contraseña se sustituye por
un valor aleatorio de 256 bits que no se guarda en ningún sitio y que nadie, tampoco el
Administrador, conoce. Después se encola un código al correo registrado, con el que el usuario
puede dejar la suya.

Un Estándar recibe **403**, incluso si construye la petición a mano sin pasar por ninguna
interfaz (RD-06):

```powershell
Invoke-WebRequest "$api/usuarios/restablecer-contrasena" -Method Post `
    -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($otro.token)" } `
    -Body (@{ usuarioId = $usuarioId } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 403
```

#### f) Cambiar la contraseña propia exige la actual (RF-CA-22)

```powershell
Invoke-WebRequest "$api/contrasenas/propia" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $token" } `
    -Body (@{ contrasenaActual = "ClaveEquivocada9"; contrasenaNueva = "NuevaClave2026" } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 422
```

Con la actual incorrecta el cambio **se rechaza y no toca nada**: ni cambia el hash, ni cierra
la sesión. La respuesta es **422 y no 401** — la identidad ya está establecida, así que un 401
haría creer al cliente que su credencial caducó (ver §6.13).

Con la actual correcta responde 200 y **cierra también la sesión que hizo la petición**, que es
lo que dice RF-CA-12; el mensaje de respuesta lo avisa para que el cliente no se entere por un
401 inesperado en la llamada siguiente.

La contraseña nueva tiene que cumplir la política de **RF-CA-14 en los tres caminos**:
recuperación, restablecimiento forzado y cambio propio.

#### Comprobación automática

```powershell
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~RecuperacionDeContrasenaTests"
```

Las 31 pruebas cubren los seis criterios de extremo a extremo sin simular nada: se habla HTTP
contra la aplicación real, el código se saca **del correo encolado** en lugar de inventarlo, y
el servidor SMTP está apagado durante toda la serie.

> **Una limitación que conviene saber.** La respuesta de pedir la recuperación es idéntica
> byte a byte, pero **no el tiempo**: para un correo registrado hay un insert y un encolado que
> no ocurren para uno inexistente. Igualarlo exigiría encolar también a las direcciones no
> registradas, que es una fuga mayor que la que se quería evitar. La enumeración por
> temporización queda aquí documentada como límite conocido, no resuelta.

### 6.15 Registrar un usuario funciona con el SMTP apagado (RF-NOT-08)

**Ésta es la prueba clave de la cola de correo.**

1. **Apaga el acceso al servidor SMTP**: deja `Correo__Host` vacío, o pon una contraseña
   deliberadamente incorrecta.
2. Registra un usuario con `POST /usuarios/registro` (ver §6.11).
3. El registro **debe funcionar**.
4. Comprueba que el correo quedó encolado, no enviado:

```sql
SELECT Destinatario, Asunto, Estado, Intentos, FechaEnvio
FROM CorreoEnCola ORDER BY CreadoEn DESC;
```

`Estado` debe ser `Pendiente` y `FechaEnvio` debe ser `NULL`.

### 6.16 El emisor de correo es un proceso aparte (RF-NOT-09)

```powershell
dotnet run --project tools/Biblioteca.Correo.Enviador
```

Debe aparecer en la consola:

```
now      Correos pendientes: 1
info     Correo <guid> entregado.
info     Proceso terminado. Enviados: 1. Con fallo: 0
```

### 6.17 Ejecutar el emisor dos veces no duplica correos (RF-NOT-12)

```powershell
dotnet run --project tools/Biblioteca.Correo.Enviador
dotnet run --project tools/Biblioteca.Correo.Enviador
```

**El segundo debe decir `No hay correos pendientes.`** y no enviar nada.

Cada envío empieza con un `UPDATE ... WHERE Estado = 'Pendiente'`. Si otro proceso ya
reclamó ese correo, la actualización afecta 0 filas y el envío se cancela.

Comprobación:

```sql
SELECT Estado, COUNT(*) FROM CorreoEnCola GROUP BY Estado;
```

Un correo enviado **no** aparece como `Pendiente` en la segunda ejecución.

### 6.18 El emisor se puede ejecutar sin que el proceso que encoló siga vivo

1. Registra un usuario con el SMTP apagado. El correo queda `Pendiente`.
2. Cierra la API por completo.
3. Enciende el SMTP: `Correo__Host`, `Correo__Usuario`, `Correo__Contrasena`.
4. `dotnet run --project tools/Biblioteca.Correo.Enviador`

El correo se envía. **Esto es lo que prueba RF-NOT-09**: el envío no depende del flujo
que creó el correo.

### RD-08 (repaso del host): los fallos internos no se filtran

```powershell
Invoke-RestMethod http://localhost:5XXX/usuarios -Headers @{ Authorization = "Bearer token-invalido" } -ErrorAction SilentlyContinue
```

La respuesta debe ser un `ProblemDetails` **sin** traza de pila, sin ruta de archivo, sin
nombre de tabla y sin la cadena de conexión. Sólo el mensaje del dominio.

### 6.19 Préstamos / Módulo de negocio: solicitar, aprobar, rechazar, devolver, declarar perdido e integración con permisos (RF-NEG-02..06, RF-NEG-09)

- **Estados y tabla única**: `src/Biblioteca.Biblioteca/Prestamos/EstadoPrestamo.cs`, `EstadosPrestamo.cs`, `TransicionesPrestamo.cs`. Estados entre 3 y 5 (`Solicitado`, `Activo`, `Devuelto`, `Rechazado`, `Perdido`). Los terminales `Devuelto`, `Rechazado`, `Perdido` no permiten salir (RF-NEG-05).
- **Punto único**: todas las transiciones se resuelven en `src/Biblioteca.Biblioteca/Prestamos/ServicioDePrestamos.cs` usando `TransicionesPrestamo.PuedeOcurrir` / tabla `Permitidas` / `Prohibidas` (RD-04).
- **Funcionalidades (RF-NEG-02)**: `Solicitar`, `Aprobar`, `Rechazar`, `Devolver`, `DeclararPerdido`, `SolicitarEspecial` (requiere permiso aprobado por Gestión de Permisos).
- **Protección**: operaciones expuestas en `src/Biblioteca.Api/Controllers/PrestamosController.cs` con `[RequiereOperacion(...)]` y declaradas en `Biblioteca.Identidad/Operaciones.cs` y `PoliticaDeOperaciones.cs` (RF-NEG-06).
- **Independencia**: la máquina de negocios no depende de los estados de Gestión de Permisos (RF-NEG-09).
- **Integración real**: `tests/Biblioteca.Biblioteca.Tests/IntegracionPrestamosPermisosTests.cs` usa componentes reales de Permisos y Negocio, verifica rechazo sin permiso y permiso tras aprobación.

#### 6.19.0 Preparar un socio y un ejemplar

El catálogo se administra por siembra o por SQL: esta entrega añade sus **lecturas**, pero no
endpoints para crear recursos ni ejemplares. La inscripción de socio, en cambio, ya no se crea
a mano: al abrir sesión el host asegura el socio del usuario con **`Socio.Id = Usuario.Id`** de
forma idempotente. `GET /socios/mio` hace la misma comprobación por si la credencial es anterior
a este cambio.

**En el contenedor (recomendado para la revisión):** al arrancar con la base vacía, la siembra
crea el Administrador, el socio de demostración y el catálogo mínimo. No hay que insertar nada:

```powershell
copy .env.example .env
docker compose up -d --build
$api = "http://localhost:8080"
$admin = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "admin@biblioteca.local"; contrasena = "Admin2026" } | ConvertTo-Json)
$socio = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "demo@biblioteca.local"; contrasena = "Demo2026" } | ConvertTo-Json)
$socioId = $socio.usuario.id
$ejemplar1 = "22222222-2222-2222-2222-222222222222"   # DEMO-1
$ejemplar2 = "33333333-3333-3333-3333-333333333333"   # DEMO-2
```

Los dos usuarios sembrados también son socios; por eso `$socio.usuario.id` sirve como
`SocioId` en las peticiones. Los ejemplares `DEMO-1` y `DEMO-2` pertenecen al recurso
*Clean Code*, con costo de reposición de 45 USD.

**En local (SQL Server accesible desde SSMS):** registra y activa la cuenta; el primer
`POST /sesion/iniciar` crea el socio automáticamente. Para comprobarlo:

```powershell
$socio = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "beto@example.com"; contrasena = "Biblioteca2026" } | ConvertTo-Json)
$cabecera = @{ Authorization = "Bearer $($socio.token)" }
Invoke-RestMethod "$api/socios/mio" -Headers $cabecera
```

Sólo el catálogo se inserta por SQL, porque no hay endpoint de creación:

```sql
-- Ejecutar una vez sobre la base Biblioteca.
DECLARE @recurso uniqueidentifier = NEWID();
DECLARE @ejemplar uniqueidentifier = NEWID();

INSERT INTO Recurso
    (Id, Titulo, Autor, Isbn, Editorial, AnioPublicacion, Genero, Activo, CostoReposicionUsd)
VALUES
    (@recurso, 'Clean Code', 'Robert C. Martin', NULL, 'Prentice Hall', 2008, 'Ingeniería', 1, 45.00);

INSERT INTO Ejemplar (Id, RecursoId, Codigo, IngresadoEn, Retirado)
VALUES (@ejemplar, @recurso, 'EJ-0001', SYSDATETIMEOFFSET(), 0);

SELECT @recurso AS recursoId, @ejemplar AS ejemplarId;
```

Las lecturas del catálogo y de los préstamos se consultan con la misma credencial:

```powershell
$recursoId = "<recursoId devuelto por el INSERT>"
Invoke-RestMethod "$api/catalogo/recursos?texto=Clean" -Headers $cabecera
Invoke-RestMethod "$api/catalogo/recursos/$recursoId/ejemplares" -Headers $cabecera
Invoke-RestMethod "$api/prestamos/mios" -Headers $cabecera

# Las rutas administrativas necesitan una sesión de Administrador:
# $cabeceraAdmin = @{ Authorization = "Bearer $($admin.token)" }
# Invoke-RestMethod "$api/prestamos?estado=Activo" -Headers $cabeceraAdmin
# Invoke-RestMethod "$api/socios" -Headers $cabeceraAdmin
```

`GET /prestamos` y `GET /socios` son administrativos; `GET /prestamos/mios`,
`GET /socios/mio` y las dos rutas de catálogo aceptan Estándar y Administrador.

Si usas `dotnet run`, sustituye `$api` por la dirección local (`http://localhost:5XXX` según
`launchSettings.json`). En el contenedor el único puerto es el `8080`.

#### 6.19.1 Recorrido de las cinco funcionalidades y de la integración con permisos

Con las sesiones del paso anterior, cada operación se provoca así. Las operaciones exitosas
devuelven un `RespuestaPrestamo` plano —sin las navegaciones `Socio`/`Ejemplar`—, así que no
hay ciclo JSON y la respuesta es `201`/`200`, no `500`.

```powershell
$cabeceraSocio = @{ Authorization = "Bearer $($socio.token)" }
$cabeceraAdmin = @{ Authorization = "Bearer $($admin.token)" }

# 1) Solicitar: nace en Solicitado. La respuesta debe ser 201, no 500.
$respuesta = Invoke-WebRequest "$api/prestamos/solicitar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ ejemplarId = $ejemplar1 } | ConvertTo-Json)
$respuesta.StatusCode                       # 201
$prestamo = $respuesta.Content | ConvertFrom-Json
$prestamo | Select-Object id, socioId, ejemplarId, estado   # estado: Solicitado

# 2) Aprobar: el Administrador lo pasa a Activo y fija la fecha límite.
$prestamo = Invoke-RestMethod "$api/prestamos/aprobar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraAdmin -Body (@{ id = $prestamo.id } | ConvertTo-Json)
$prestamo | Select-Object estado, entregadoEn, fechaLimite   # Activo

# 3) Devolver: sólo el socio dueño. El estado queda Devuelto.
$prestamo = Invoke-RestMethod "$api/prestamos/devolver" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ id = $prestamo.id } | ConvertTo-Json)
$prestamo.estado                            # Devuelto

# 4) Transición prohibida: devolver otra vez Devuelto -> Devuelto no está permitido.
$rechazo = Invoke-WebRequest "$api/prestamos/devolver" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ id = $prestamo.id } | ConvertTo-Json) -SkipHttpErrorCheck
$rechazo.StatusCode                         # 422
($rechazo.Content | ConvertFrom-Json).codigo # prestamo.transicionProhibida

# 5) Rechazar: usa el segundo ejemplar para no mezclarlo con el anterior.
$otro = Invoke-RestMethod "$api/prestamos/solicitar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ ejemplarId = $ejemplar2 } | ConvertTo-Json)
$otro = Invoke-RestMethod "$api/prestamos/rechazar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraAdmin -Body (@{ id = $otro.id; motivo = "No procede" } | ConvertTo-Json)
$otro | Select-Object estado, motivo         # Rechazado, No procede

# 6) Declarar perdido: se vuelve a pedir el DEMO-2, se aprueba y se declara perdido.
#    Con una clave válida de tasas devuelve 200 y la multa; sin ella devuelve 422
#    prestamo.tasaNoDisponible y el préstamo sigue Activo.
$perdido = Invoke-RestMethod "$api/prestamos/solicitar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ ejemplarId = $ejemplar2 } | ConvertTo-Json)
$perdido = Invoke-RestMethod "$api/prestamos/aprobar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraAdmin -Body (@{ id = $perdido.id } | ConvertTo-Json)
$perdido = Invoke-RestMethod "$api/prestamos/declarar-perdido" -Method Post -ContentType "application/json" `
    -Headers $cabeceraAdmin -Body (@{ id = $perdido.id; motivo = "Lo perdí" } | ConvertTo-Json)
$perdido | Select-Object estado, multaUsd, tasaUsada, multaDop   # Perdido + multa congelada
```

**Solicitar especial:** primero se comprueba que sin permiso se rechaza; después se crea y
aprueba una solicitud real de `prestamos.especial` y se repite. El rechazo no crea préstamo,
así que el ejemplar sigue libre:

```powershell
# Sin permiso: 422 prestamo.permisoRequerido.
$sinPermiso = Invoke-WebRequest "$api/prestamos/solicitar-especial" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ ejemplarId = $ejemplar1 } | ConvertTo-Json) -SkipHttpErrorCheck
$sinPermiso.StatusCode                      # 422
($sinPermiso.Content | ConvertFrom-Json).codigo # prestamo.permisoRequerido

# Crear y aprobar la solicitud de permiso con Gestión de Permisos.
$solicitud = Invoke-RestMethod "$api/solicitudes" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ operacion = "prestamos.especial" } | ConvertTo-Json)
$solicitud.estado                           # Pendiente
Invoke-RestMethod "$api/solicitudes/aprobar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraAdmin -Body (@{ solicitudId = $solicitud.id } | ConvertTo-Json) | Out-Null

# Ahora sí: 201 y el préstamo nace Solicitado.
$especial = Invoke-RestMethod "$api/prestamos/solicitar-especial" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ ejemplarId = $ejemplar1 } | ConvertTo-Json)
$especial.estado                            # Solicitado
```

**El dueño de la devolución:** con el préstamo especial ya aprobado, un Administrador que no
es el socio recibe `403`; el socio dueño sí puede devolverlo:

```powershell
$especial = Invoke-RestMethod "$api/prestamos/aprobar" -Method Post -ContentType "application/json" `
    -Headers $cabeceraAdmin -Body (@{ id = $especial.id } | ConvertTo-Json)

$ajeno = Invoke-WebRequest "$api/prestamos/devolver" -Method Post -ContentType "application/json" `
    -Headers $cabeceraAdmin -Body (@{ id = $especial.id } | ConvertTo-Json) -SkipHttpErrorCheck
$ajeno.StatusCode                           # 403
($ajeno.Content | ConvertFrom-Json).codigo  # prestamo.noEsDueno

(Invoke-RestMethod "$api/prestamos/devolver" -Method Post -ContentType "application/json" `
    -Headers $cabeceraSocio -Body (@{ id = $especial.id } | ConvertTo-Json)).estado  # Devuelto
```

En local, el estado persistido se comprueba sin confiar en la respuesta:

```sql
SELECT Estado, Motivo, EntregadoEn, ResueltoEn
FROM Prestamo
WHERE Id = '<id>';
```

Las pruebas de la máquina llaman a la operación real y releen el estado desde un contexto
nuevo; por eso detectan tanto una transición prohibida que se ejecuta como una condición de
negocio que se omite.

#### 6.19a La multa del préstamo perdido usa una API externa

`DeclararPerdido` calcula la multa como el **costo de reposición del ejemplar en USD** (columna
`CostoReposicionUsd` de `Recurso`) convertido a pesos dominicanos con la **tasa del día** de una
API externa de tasas de cambio. El cálculo entero vive en el punto único del dominio
(`ServicioDePrestamos.DeclararPerdidoAsync`), que pide la tasa por el puerto
`IProveedorDeTasaDeCambio`; la implementación HTTP es cosa del host (`RD-02`), así que el
negocio se prueba sin red con un proveedor falso (RD-12). Ver la sección
[«API externa»](#api-externa) para el comportamiento sin clave y con clave real.

La multa queda **congelada** en el préstamo (`MultaUsd`, `TasaUsada`, `MultaDop`,
`MultaCalculadaEn`): consultar el préstamo después no la recalcula con otra tasa.

#### 6.19b Un ejemplar ya prestado se rechaza de forma controlada

Pedir un ejemplar con un préstamo vivo (`Solicitado` o `Activo`) responde `422` con
`prestamo.ejemplarNoDisponible`, igual que el resto de rechazos del dominio (RD-07). La
disponibilidad **no** es una columna de `Ejemplar`: se deriva de los préstamos vivos, con el
índice único filtrado `UX_Prestamo_EjemplarVivo` de garantía frente a dos solicitudes
simultáneas.

```powershell
# Respuesta esperada (422):
{"title":"El ejemplar ya tiene un préstamo vivo: no se puede pedir hasta que se devuelva o se resuelva.","status":422,"codigo":"prestamo.ejemplarNoDisponible"}
```

### 6.20 Gestión de permisos: solicitud, aprobación, rechazo y aplicación automática (RF-GP-01..07)

Las solicitudes viven en las tablas `SolicitudPermiso` y `Permiso` (pieza 2). Las transiciones se resuelven en un único punto (`TransicionesSolicitud`), la autorización se verifica en el servidor y la aplicación del permiso es automática al aprobar (RF-GP-05). El permiso otorgado se consulta **en vivo** por el guard, sin necesidad de volver a iniciar sesión.

```powershell
# Preparación: tener un usuario Estándar y un usuario Administrador.
# - En la composición ya están sembrados (ver «Contenedor»): admin@biblioteca.local
#   y demo@biblioteca.local, ambos socios de la biblioteca.
# - En local, usa los creados en los pasos anteriores o créalos con SSMS.
```

#### 6.20a Crear una solicitud (RF-GP-01)
Un usuario Estándar crea una solicitud; nace en `Pendiente`.

```http
POST http://localhost:5XXX/solicitudes
Cookie: ...credencial de sesión del Estándar...
{"operacion":"usuarios.listar"}
```

Respuesta esperada: `202 Accepted` con `id`, `estado`: `"Pendiente"`, `operacion`, `creadaEn`.  
Comprobar en SQL: `SELECT Estado FROM SolicitudPermiso WHERE Id = '<guid>'` → `Pendiente`.

#### 6.20b Un Administrador consulta las pendientes; un Estándar no ve las de otros (RF-GP-02)
```http
GET http://localhost:5XXX/solicitudes/pendientes
Cookie: ...credencial de sesión del Administrador...
```
Respuesta: `200 OK` con la lista de pendientes.  
Un Estándar que llame a la misma ruta recibe `403 Forbidden`.  
El Estándar puede consultar las suyas: `GET /solicitudes/mias` devuelve solo las creadas por él (nunca las de otros).

#### 6.20c Aprobar registra quién y cuándo (RF-GP-03)
```http
POST http://localhost:5XXX/solicitudes/aprobar
Cookie: ...credencial de sesión del Administrador...
{"solicitudId":"<guid>"}
```
Respuesta: `200 OK` con `estado`: `"Aplicada"`, `aprobadaPorId`, `aprobadaEn`, `aplicadaEn`.  
Comprobar en SQL: `SolicitudPermiso` tiene `AprobadaPorId`, `AprobadaEn`, `AplicadaEn` no nulos; `Permiso` se ha creado con `UsuarioId` = solicitante y `Operacion` = la solicitada.

#### 6.20d Rechazar exige motivo (RF-GP-04)
```http
POST http://localhost:5XXX/solicitudes/rechazar
Cookie: ...credencial de sesión del Administrador...
{"solicitudId":"<guid>","motivo":"No procede"}
```
Respuesta: `200 OK` con `estado`: `"Rechazada"`, `rechazadaPorId`, `rechazadaEn`, `motivoRechazo`.  
Si se omite o deja vacío el motivo, el rechazo **no se completa** con `400 BadRequest`/`422 UnprocessableEntity` y el estado permanece `Pendiente`.  
Comprobar en SQL: `MotivoRechazo` guardado, `RechazadaPorId/RechazadaEn` registrados.

#### 6.20e Aplicación automática (RF-GP-05)
Tras aprobar la solicitud del Estándar para `usuarios.listar`:
1. El Estándar, **con la misma sesión**, llama a `GET /usuarios` (operación reservada a Administrador).
2. Antes de aprobar recibía `403 Forbidden`.
3. **Tras la aprobación recibe `200 OK`** sin volver a iniciar sesión: el guard consulta el permiso otorgado **en vivo**.

#### 6.20f Transiciones prohibidas y estado sin cambios (RF-GP-06)
- **Aprobar dos veces la misma solicitud:** la segunda aprobación se rechaza con `422 UnprocessableEntity`/`409 Conflict`/`400` según el caso y **el estado no cambia** (sigue `Aplicada`).
- **Pasar de `Rechazada` a `Aplicada`:** se rechaza y **el estado sigue `Rechazada`**.
Las transiciones solo son las declaradas en `TransicionesSolicitud` (tabla única).

#### 6.20g Nadie resuelve su propia solicitud (RF-GP-07)
Un Administrador que intenta aprobar o rechazar una solicitud creada por **él mismo** recibe un rechazo (`422 UnprocessableEntity`) y **el estado no cambia** (sigue `Pendiente`).

Las pruebas unitarias de `tests/Biblioteca.Permisos.Tests` verifican estos casos directamente sobre el dominio sin levantar la aplicación completa (RD-12).

### 6.21 Administrar usuarios: listado, cambio de rol y desactivación (RF-CA-04, 05, 06, 08, 20, 21)

Cuatro endpoints, todos reservados al Administrador:

| Método | Ruta | Criterio |
|---|---|---|
| `GET` | `/usuarios` | RF-CA-21, RF-CA-04 |
| `POST` | `/usuarios/cambiar-rol` | RF-CA-08, RF-CA-04 |
| `POST` | `/usuarios/desactivar` | RF-CA-20 |
| `POST` | `/usuarios/reactivar` | RF-CA-20 |

**No hay endpoint para crear al primer Administrador**, y es deliberado: un endpoint que
promoviera a Administrador sería una vía para que cualquiera se autoasignara el rol. El primer
Administrador se nombra sobre la base, una vez, y a partir de ahí ya se usa la API:

```sql
UPDATE Usuario SET Rol = 'Administrador' WHERE Correo = 'ana@example.com';
```

En lo que sigue, `$admin` es la sesión de un Administrador y `$socio` la de un Estándar, las dos
con §6.11 y §6.13 explican cómo tenerlas:

```powershell
$api = "http://localhost:5XXX"
$admin = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "ana@example.com"; contrasena = $clave } | ConvertTo-Json)
$socio = Invoke-RestMethod "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "beto@example.com"; contrasena = $clave } | ConvertTo-Json)
$socioId = $socio.usuario.id
```

#### a) El listado muestra el rol y el estado, y no expone hashes ni tokens (RF-CA-21)

```powershell
$cuerpo = (Invoke-WebRequest "$api/usuarios" -Headers @{ Authorization = "Bearer $($admin.token)" }).Content
($cuerpo | ConvertFrom-Json) | Select-Object correo, rol, activo, creadoEn
```

Cada fila trae exactamente siete campos: `id`, `nombre`, `correo`, `rol`, `activo`, `creadoEn` y
`passwordCambiadoEn`. No hay ningún campo de hash, token ni código, y no es que se filtren: el
listado se proyecta en SQL a un `record ResumenDeUsuario` que no los tiene, así que
`PasswordHash` ni siquiera llega a salir de la base. Para verlo en la respuesta completa:

```powershell
$cuerpo -match "hash"      # False
$cuerpo -match "token"     # False
```

Y para verlo en la base, al lado de un usuario normal:

```sql
SELECT TOP 1 Correo, LEN(PasswordHash) AS LongitudDelHash FROM Usuario ORDER BY CreadoEn DESC;
```

Un Estándar recibe **403**, incluso con la petición escrita a mano (RF-CA-06, RD-06):

```powershell
Invoke-WebRequest "$api/usuarios" -Headers @{ Authorization = "Bearer $($socio.token)" } `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 403
```

#### b) Un Estándar no cambia ningún rol, ni el suyo (RF-CA-08)

Las dos frases del criterio son la misma comprobación. En cuanto se declara la operación
`UsuariosCambiarRol`, que `PoliticaDeOperaciones` reserva al Administrador (§6.10), las dos
peticiones mueren en el guard **antes de tocar nada**:

```powershell
# Su propio rol:
Invoke-WebRequest "$api/usuarios/cambiar-rol" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($socio.token)" } `
    -Body (@{ usuarioId = $socioId; rol = "Administrador" } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 403

# El de otro:
Invoke-WebRequest "$api/usuarios/cambiar-rol" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($socio.token)" } `
    -Body (@{ usuarioId = $usuarioId; rol = "Administrador" } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 403
```

No hay ninguna regla especial para «el propio». La misma los cubre a los dos, que es lo que
pide el criterio: que el rechazo no dependa de a quién se dirige.

#### c) Un Administrador cambia el rol (RF-CA-08, RF-CA-04)

```powershell
Invoke-RestMethod "$api/usuarios/cambiar-rol" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($admin.token)" } `
    -Body (@{ usuarioId = $socioId; rol = "Administrador" } | ConvertTo-Json)
# {"usuarioId":"...","rolAnterior":"Estandar","rolNuevo":"Administrador","sesionesCerradas":1}
```

Una cosa que conviene mirar después:

```powershell
Invoke-WebRequest "$api/usuarios" -Headers @{ Authorization = "Bearer $($socio.token)" } `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 401: su credencial lleva
                                                            # el rol viejo dentro
```

La credencial de `$socio` **deja de servir**, y por dos motivos distintos según hacia dónde
fuese el cambio: un Estándar ascendido necesitaría entrar otra vez para que su credencial
reflejara el ascenso, y un Administrador degradado conservaría el acceso a la administración
hasta que venciera su credencial, que es un agujero de seguridad. Cerrar las sesiones evita las
dos cosas. Por eso la respuesta dice cuántas se han cerrado.

El rol **sustituye** al anterior, no se añade al lado. «Todo usuario tiene exactamente un rol»
(RF-CA-04) no es una promesa del código: es una consecuencia de la forma de la operación,
porque no existe el camino que deje dos. El enum tiene exactamente dos valores, y una prueba
comprueba que todo valor del enum tiene sitio en la política de operaciones:

```powershell
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~AdministracionDeUsuariosTests"
```

Un rol que no existe se rechaza con **422** y el motivo de la pieza, no con el 400 opaco de la
deserialización:

```powershell
Invoke-WebRequest "$api/usuarios/cambiar-rol" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($admin.token)" } `
    -Body (@{ usuarioId = $socioId; rol = "Superusuario" } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 422
```

Los tres rechazos del endpoint usan la misma distinción, y conviene tenerla presente porque
**«ese rol no existe» y «el cuerpo está mal escrito» no son lo mismo**:

| Cuerpo | Código | Por qué |
|---|---|---|
| `{"rol": "Superusuario"}` | **422** | La forma es correcta; el rol que nombra no existe |
| `{"rol": 7}` | **400** | El campo es un nombre de rol, no un número |
| `{}` | **400** | Falta un campo obligatorio |

Un 7 no es un rol escrito de otra manera, es otra cosa. Con el enum en la firma del cuerpo, las
dos primeras filas devolvían el mismo 400 de «no se pudo convertir», acompañado además de que
falta el cuerpo entero —porque al fallar el enlace el resto del modelo queda en `null`—, que es un
mensaje que no habla de un rol inexistente. El campo es texto ahora y lo traduce la acción, que
es lo que le toca al host (RD-02); decidir qué roles existen sigue siendo de la pieza
(`Enum.IsDefined` en `CambiarRolAsync`).

Cambiar un usuario a un rol que ya tiene también da 422, y **no le cierra las sesiones**: un
cambio que no cambia nada no debe expulsar a nadie.

#### d) Desactivar y reactivar (RF-CA-20)

El criterio tiene tres partes y las tres se comprueban aquí:

```powershell
# 1. Desactivar. Responde cuántas sesiones se han cerrado.
Invoke-RestMethod "$api/usuarios/desactivar" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($admin.token)" } `
    -Body (@{ usuarioId = $socioId } | ConvertTo-Json)
# {"usuarioId":"...","activo":false,"sesionesCerradas":1}

# 2. La sesión que ya estaba abierta deja de servir.
Invoke-WebRequest "$api/sesion/yo" -Headers @{ Authorization = "Bearer $($socio.token)" } `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 401

# 3. Y tampoco puede iniciar sesión otra vez.
Invoke-WebRequest "$api/sesion/iniciar" -Method Post -ContentType "application/json" `
    -Body (@{ correo = "beto@example.com"; contrasena = $clave } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 401
```

Y un Administrador **no puede desactivarse a sí mismo**, que es la tercera frase del criterio:

```powershell
Invoke-WebRequest "$api/usuarios/desactivar" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($admin.token)" } `
    -Body (@{ usuarioId = $admin.usuario.id } | ConvertTo-Json) `
    -SkipHttpErrorCheck | Select-Object StatusCode        # 422
```

Es **422 y no 403**, y la diferencia es el fondo: el que llama está autorizado, y es el único
que puede hacer esto a cualquiera. Lo que no puede es aplicar el signo de menos sobre su
propia cuenta. Con 403 se le diría «no estás autorizado», que es falso.

La comprobación vive en el servicio, no en el endpoint, y el identificador de quien llama sale
del claim que escribió el autenticador, nunca del cuerpo de la petición: si fuera un parámetro,
la única comprobación de seguridad del sistema dependería de un dato que elige el cliente.

Reactivar es el camino de vuelta, y **no devuelve las sesiones anteriores**: el usuario tiene
que entrar otra vez.

```powershell
Invoke-RestMethod "$api/usuarios/reactivar" -Method Post -ContentType "application/json" `
    -Headers @{ Authorization = "Bearer $($admin.token)" } `
    -Body (@{ usuarioId = $socioId } | ConvertTo-Json)
# {"usuarioId":"...","activo":true,"sesionesCerradas":0}
```

> **Reactivar no levanta el bloqueo por cinco intentos fallidos (RF-CA-19).** Desactivar y
> bloquear son dos cosas distintas, y reactivar no promete la segunda: el bloqueo expira solo a
> los quince minutos. Hay una prueba que lo fija, con un usuario de control que sí puede entrar
> después de reactivarlo — sin ese control, la comprobación no probaría nada.

> **La cuenta desactivada se rechaza en cada petición, no sólo al iniciar sesión.** El
> autenticador comprueba `Usuario.Activo` cada vez que resuelve una credencial, además de que
> desactivar cierre las sesiones. Es la segunda red: si alguien desactiva una cuenta por un
> camino que no pase por el servicio (SQL, una consola de soporte, un endpoint futuro), la
> credencial sigue sin servir. Antes de este *pull request* el comentario del propio
> autenticador ya prometía esa comprobación y el código no la hacía.

#### Comprobación automática

```powershell
dotnet test tests/Biblioteca.Api.Tests --filter "FullyQualifiedName~AdministracionDeUsuariosTests"
```

Las 29 pruebas hablan HTTP contra la aplicación real y miran la base de verdad. Las que más
importan son las de rechazo: las cuatro operaciones de administración se barren con un Estándar
—con la petición construida a mano, sin los ayudantes del cliente—, sin credencial y con una
credencial cerrada. Son las que vigilan el hilo de §6.10.

> **Un fallo que estas pruebas destaparon.** El proyecto tenía
> `ConfigureHttpJsonOptions(... Add(new JsonStringEnumConverter()))`, que configura el
> serializador de las APIs mínimas y de `HttpResponse.Json`, **no** el de los controladores. Como
> todas las respuestas de esta API salen de controladores, esa línea no hacía nada. El síntoma era
> que `POST /usuarios/cambiar-rol` con `{"rol": "Administrador"}` devolvía 400, y el listado
> devolvía `"rol": 0` mientras `/sesion/iniciar` devolvía `"rol": "Estandar"`: dos endpoints con
> el mismo enum, de dos maneras distintas, en la misma API. El converter se movió a
> `AddJsonOptions`. Es el tercer caso de la misma familia que §6.10 y que el autenticador: código
> que no hace lo que su comentario o su configuración prometen. Los tres se encontraron **escribiendo
> las pruebas** de este *pull request*, no leyendo el código con calma.

#### Qué NO incluye

- **Que un Administrador no pueda degradarse a sí mismo.** El enunciado lo prohíbe
  explícitamente para desactivar (RF-CA-20) y **no** lo dice para cambiar el rol (RF-CA-08). La
  asimetría es del enunciado, no un descuido, y no se inventa una regla que no está escrita. Si
  algún día se pide, es una comprobación en `CambiarRolAsync`, igual que la de
  autodesactivación.
- ~~**Auditoría de quién cambió el rol de quién y cuándo.**~~ Ya no es exclusión: la
  Asignación 4 la añadió en `ServicioDeAdministracion` y se comprueba en §6.25.

---

### 6.22 Manejador de documentos: subir, listar, descargar y eliminación lógica (RF-DOC-01..04)

La pieza 3 del Core vive en `src/Biblioteca.Documentos` con su propio contexto
(`DocumentosDbContext`, la quinta migración) y su propia tabla `Documento`. El archivo físico
se guarda fuera de la base, en un almacén por contenido sin nombre de usuario en la ruta
(`{id}.bin`), de modo que nadie puede deducir dueño o contenido desde el sistema de archivos.
La pieza no conoce el proveedor de base ni HTTP: el host registra el almacén y las opciones
(RD-01, RD-02).

Todas las operaciones exigen sesión válida (`[RequiereOperacion]` con las operaciones
`Documentos*`, declaradas en `PoliticaDeOperaciones` como Estándar o Administrador, RD-06/07).

#### 6.22a Subir (RF-DOC-01)

```powershell
$tok = "...credencial de sesión de un usuario..."
curl.exe -s -X POST http://localhost:8080/documentos -H "Authorization: Bearer $tok" -F "archivo=@informe.pdf"
```

Respuesta `201 Created` con el documento: `id`, `nombre`, `tipo` (MIME que reporta el
cliente), `tamanoEnBytes`, `subidoPor` (Id del usuario), `subidoEn`. Se registran los cinco
datos del criterio.

Rechazos controlados (RD-07): sin archivo o sin nombre → `400`; sin sesión → `401`; el archivo
que excede el límite (`Documentos__TamanoMaximoEnBytes`, 25 MB por defecto) → `422`
`documento.demasiadoGrande`.

#### 6.22b Listar sin ver los ajenos (RF-DOC-02)

```powershell
curl.exe -s http://localhost:8080/documentos -H "Authorization: Bearer $tok"
```

- Un Estándar ve **sólo los suyos** (nunca los eliminados, nunca los de otros).
- Un Administrador ve todos los vivos: la administración lo exige para atender reportes.
- El registro lleva `subidoPor`: la lista se filtra en el servicio, no después.

#### 6.22c Descargar: sólo el dueño o un Administrador (RF-DOC-03)

```powershell
curl.exe -s "http://localhost:8080/documentos/descargar?id=<guid>" -H "Authorization: Bearer $tok" -o informe.pdf
```

El dueño recibe `200` con el contenido y el `Content-Type`. Otro usuario Estándar recibe
`403 documento.noEsDueno`; un id inexistente recibe `404` igual que uno eliminado, para no
revelar qué existió (RD-08).

#### 6.22d Eliminación lógica, no física (RF-DOC-04)

```powershell
curl.exe -s -X POST http://localhost:8080/documentos/eliminar -H "Authorization: Bearer $tok" -H "Content-Type: application/json" -d '{\"id\":\"<guid>\"}'
```

`Eliminar` del dueño (o de un Administrador) marca `Eliminado = true` con fecha y quién. La
fila y el archivo físico se conservan: el borrado es recuperable por base y el listado y la
descarga dejan de verlo inmediatamente (responde `404`, igual que si nunca existió).

#### 6.22e Los archivos sobreviven a destruir el contenedor (RF-DOC-05, RD-09)

La ruta `Documentos__RutaDeArchivos` apunta al volumen con nombre `documentos` de la
composición. Ver la sección [«Contenedor»](#contenedor): `docker compose down` **sin** `-v`
deja el contenedor destruido y los archivos en su sitio; tras `up` el documento sigue
descargándose y los usuarios siguen iniciando sesión (la base vive en su propio volumen).

Todo lo anterior, sin levantar la aplicación: `tests/Biblioteca.Documentos.Tests` (18 pruebas,
RD-12), contra el servicio real con almacén en carpeta temporal.

### 6.23 Notificaciones (RF-NOT-01..07) y cola de correos (RF-NOT-08..13)

La secuencia reproducible desde una base recién sembrada está en
[«Notificaciones»](#notificaciones). Resume los siete tipos de evento, la bandeja propia,
la preferencia de correo y el procesador con perfil `correo`, sin tocar `.env`.

```powershell
dotnet test tests/Biblioteca.Notificaciones.Tests
dotnet test tests/Biblioteca.Correo.Tests
```

5 + 9 pruebas, sin base ni SMTP (RD-12). El tope de reintentos es
`Correo__MaximoIntentos = 3` (§3).

### 6.24 Reportes con agregación (RF-REP-01..05)

La secuencia reproducible está en [«Reportes»](#reportes): filas por estado, puntualidad
por editorial, ámbito del Estándar y dos períodos sobre los mismos datos.

```powershell
dotnet test tests/Biblioteca.Reportes.Tests
```

6 pruebas con contextos InMemory (RD-12). Las respuestas son filas ya agregadas, sin
identificadores de solicitud, préstamo ni socio (RF-REP-01, RF-REP-03, RF-REP-04).

### 6.25 Historial de auditoría (RF-AUD-01..07)

La Pieza 6 guarda quién actuó, qué acción, qué entidad y qué identificador, cuándo
(UTC, con el `TimeProvider` inyectado), el valor anterior y el valor nuevo. Se auditan
las tres resoluciones de solicitudes de permiso, la subida y eliminación de documentos,
el cambio de rol, la desactivación y reactivación de usuarios, y el restablecimiento de
contraseña propio y forzado. En este último caso queda registrado quién lo inició;
**nunca** se guarda la contraseña ni el código de recuperación: los valores son JSON de
claves explícitas construidas con `ValoresDeAuditoria`.

```powershell
dotnet test tests/Biblioteca.Auditoria.Tests
```

15 pruebas sin base ni SMTP: usan contextos InMemory, reloj falso y SMTP doblado. La
consulta es `GET /auditoria?usuarioId=...&entidad=...&desde=...&hasta=...`, filtrable por
usuario, entidad y rango de fechas. Sólo responde para un Administrador; un Estándar
recibe `403` con `auditoria.accesoDenegado`. No existen endpoints de edición ni de
borrado, y el DbContext rechaza cualquier `Modified` o `Deleted` con
`auditoria.inmutable` (RF-AUD-06).

---

## 7. Dónde está cada cosa

### Requisitos → código

| Requisito | Dónde está |
|---|---|
| **RF-CA-05** — un solo punto de exigencia de rol | `src/Biblioteca.Identidad/PoliticaDeOperaciones.cs` |
| RF-CA-05 — que no se pueda saltar | `src/Biblioteca.Api/Seguridad/ValidarOperacionesDeclaradasConvention.cs` |
| RF-CA-05 — que la exigencia de rol se evalúe de verdad | `RequisitoDeOperacion`, en la política de repliego de `Program.cs` + `RequisitoDeOperacionHandler` (§6.10) |
| **RD-10 / RF-CA-16 / RF-CA-09** — la base de los enlaces del correo | `OpcionesCorreo.UrlBasePublica` (`Correo__UrlBasePublica`), validada al arrancar en `Program.cs`; la usan `UsuariosController` y `ContrasenasController` (§3) |
| RF-CA-04 — dos roles, y todo usuario tiene exactamente uno | `Rol` (enum de dos valores) + `ServicioDeAdministracion.CambiarRolAsync`, que **sustituye** el rol |
| RF-CA-04 — que ningún rol quede fuera de la tabla | `PoliticaDeOperaciones.Requisitos` + prueba `Todo_rol_del_enum_aparece_en_la_politica_de_operaciones` |
| **RF-CA-06 / RD-06** — el Estándar recibe un rechazo explícito | `[RequiereOperacion]` en la acción + `RequisitoDeOperacionHandler`, evaluado en la política de repliego (§6.10, §6.20) |
| **RF-CA-21** — el listado con rol y estado | `GET /usuarios` + `ServicioDeAdministracion.ListarAsync`, proyectado a `ResumenDeUsuario` en SQL |
| RF-CA-21 — el listado nunca lleva hashes ni tokens | `ResumenDeUsuario` no tiene ningún campo de ese tipo, y la proyección ocurre en SQL: `PasswordHash` no sale de la base |
| **RF-CA-08** — cambio de rol, sólo Administrador | `ServicioDeAdministracion.CambiarRolAsync` + `POST /usuarios/cambiar-rol` |
| RF-CA-08 — ni el propio ni el ajeno | El guard rechaza antes de ejecutar; no hace falta una regla aparte (§6.20b) |
| RF-CA-08 — el rol de la credencial no se queda viejo | `IServicioDeSesiones.CerrarTodasAsync` en el mismo cambio, con el mismo contexto |
| **RF-CA-20** — desactivar y reactivar | `ServicioDeAdministracion.DesactivarAsync` / `.ReactivarAsync` + `POST /usuarios/desactivar` y `/reactivar` |
| RF-CA-20 — la cuenta inactiva no entra | `ServicioDeAcceso.AutenticarAsync`, comprobado **después** de la contraseña |
| RF-CA-20 — sus credenciales dejan de servir | `IServicioDeSesiones.CerrarTodasAsync` **y** la revalidación de `Usuario.Activo` en `AutenticacionPorSesion`, en cada petición |
| RF-CA-20 — no se puede desactivar a sí mismo | `DesactivarAsync`, con el `actorId` que sale del claim, no del cuerpo (§6.20d) |
| **RF-CA-04 / 06 / 08 / 20 / 21** — las cuatro acciones | `UsuariosController.Listar` / `.CambiarRol` / `.Desactivar` / `.Reactivar` |
| **RF-CA-04 / 06 / 08 / 20 / 21** — comprobación automática | `tests/Biblioteca.Api.Tests/AdministracionDeUsuariosTests.cs` (29 pruebas) |
| RF-CA-02 — hash con sal por usuario | `PasswordHasher<Usuario>`, inyectado en `ServicioDeRegistro` (decisión en `docs/diseno-de-componentes.md`, §4.5) |
| RF-CA-14 — política de contraseñas | `src/Biblioteca.Identidad/Password/PoliticaDeContrasenas.cs` |
| RF-CA-01 — correo único | Índice `UQ_Usuario_Correo`, aplicado en `IdentidadDbContext.cs` |
| RF-CA-01 — el rechazo, no sólo el índice | `ServicioDeRegistro.RegistrarAsync` (comprobación previa + traducción de la carrera del índice) |
| **RF-CA-15** — la cuenta nace inactiva | `ServicioDeRegistro.RegistrarAsync` (`Activo = false`) |
| **RF-CA-16** — enlace de un solo uso | `TokenActivacion.EstaVigente` + `ServicioDeRegistro.ActivarAsync` |
| **RF-CA-17** — reenvío sin revelar correos | `ServicioDeRegistro.ReenviarActivacionAsync` |
| **RF-CA-01/02/14/15/16/17** — las tres acciones | `src/Biblioteca.Api/Controllers/UsuariosController.cs` |
| **RF-CA-01/02/14/15/16/17** — comprobación automática | `tests/Biblioteca.Api.Tests/RegistroYActivacionTests.cs` (19 pruebas) |
| **RF-CA-03** — inicio de sesión | `ServicioDeAcceso.AutenticarAsync` + `SesionController.Iniciar` |
| RF-CA-03 — rechazo que no revela qué falló | `ServicioDeAcceso.CredencialesInvalidas` + hash señuelo por temporización |
| RF-CA-03 — 401 y no 403 | `TipoError.NoAutenticado` → `ManejadorDeExcepciones` |
| **RF-CA-07** — consulta del autenticado | `GET /sesion/yo` + `ServicioDeAcceso.ConsultarYoAsync` |
| RF-CA-15 / 16 — token de activación | `TokenActivacion` + `GeneradorDeSecretos` |
| **RF-CA-15** — la cuenta inactiva no entra | `ServicioDeAcceso.AutenticarAsync`, comprobado **después** de la contraseña |
| **RF-CA-18** — el cierre es efectivo | `SesionController.Cerrar` → `IServicioDeSesiones.CerrarAsync` |
| RF-CA-12 / 18 / 20 — revocación | `IServicioDeSesiones.CerrarAsync` / `.CerrarTodasAsync` |
| **RF-CA-19** — bloqueo tras 5 intentos | `ServicioDeAcceso.AutenticarAsync` + `Usuario.IntentosFallidos` / `BloqueadoHasta` |
| **RF-CA-09** — la respuesta no revela qué correos existen | `ContrasenasController.IniciarRecuperacion` (202 fijo) + `ServicioDeContrasenas.IniciarRecuperacionAsync` (devuelve `void`) |
| **RF-CA-10** — código de un solo uso, con vencimiento | `CodigoRecuperacion.EstaVigente` + `ServicioDeContrasenas.EmitirCodigoAsync` / `.BuscarCodigoVigenteAsync` |
| RF-CA-10 — el enlace del correo no gasta el código | `GET /contrasenas/recuperacion` → `.ComprobarCodigoAsync` |
| RF-CA-10 — sale por la cola, no por SMTP | `ServicioDeContrasenas.EmitirCodigoAsync` → `IEncolaCorreo`, `Plantilla = "recuperacion"` |
| **RF-CA-11** — la nueva sirve y la anterior deja de servir | `ServicioDeContrasenas.SustituirContrasenaYCerrarSesionesAsync` (`PasswordHasher<Usuario>`) |
| **RF-CA-12** — se cierran las sesiones abiertas | `IServicioDeSesiones.CerrarTodasAsync`, con el mismo contexto del cambio |
| **RF-CA-13** — restablecimiento forzado | `ServicioDeContrasenas.ForzarRestablecimientoAsync` + `POST /usuarios/restablecer-contrasena` |
| **RF-CA-22** — cambio propio con la actual | `ServicioDeContrasenas.CambiarPropiaAsync` + `POST /contrasenas/propia` |
| RF-CA-14 — la política se cumple en los tres caminos | `PoliticaDeContrasenas.Validar`, llamado antes de tocar la base en cada uno |
| RF-CA-09/10/11/12/22 — las cinco acciones | `src/Biblioteca.Api/Controllers/ContrasenasController.cs` |
| RF-CA-09/10/11/12/13/22 — comprobación automática | `tests/Biblioteca.Api.Tests/RecuperacionDeContrasenaTests.cs` (31 pruebas) |
| **RF-NOT-01..05** — eventos y bandeja propia | `src/Biblioteca.Notificaciones/ServicioDeNotificaciones.cs` + `NotificacionesController.cs` |
| **RF-NOT-06** — doble canal interno + correo | `PublicadorDeNotificaciones` + `IEncolaCorreo` |
| **RF-NOT-07** — preferencia de correo | `PreferenciaDeNotificacion` + `POST /notificaciones/correo/desactivar` / `activar` |
| **RF-NOT-08** — encolar, no enviar | `EncolaCorreo` + puerto `IEncolaCorreo` (que vive en el Core, §4) |
| **RF-NOT-09** — envío en proceso aparte | `tools/Biblioteca.Correo.Enviador` + servicio `enviador` del perfil `correo` |
| **RF-NOT-10** — reintentos limitados | `PoliticaDeReintentos` + `Correo__MaximoIntentos = 3` (§3) |
| **RF-NOT-11** — estado y último error visibles | `GET /correo/cola` + `ConsultaDeCorreo` |
| **RF-NOT-12** — sin envíos duplicados | `SmtpEntregador.EntregarAsync` (reclamo condicional) |
| RF-NOT-13 — credenciales SMTP del entorno | `OpcionesCorreo` + `appsettings.json` (sólo nombres) |
| **RF-REP-01** — solicitudes por estado | `src/Biblioteca.Reportes/ServicioDeReportes.cs` + `GET /reportes/solicitudes-por-estado` |
| **RF-REP-02/03** — puntualidad por editorial, sin entidades | `PuntualidadPorEditorialAsync` + `GET /reportes/puntualidad-por-editorial` |
| **RF-REP-04** — el Estándar ve sólo lo suyo | `ServicioDeReportes` (filtro por `usuarioId`, no en el controlador) |
| **RF-REP-05** — dos períodos, mismos datos | Filtro `ResueltoEn` / `CreadaEn` + siembra de hace 40 y 5 días |
| **RF-AUD-01** — siete datos por entrada | `RegistroAuditoria` + `EntradaAuditoria` (núcleo) |
| **RF-AUD-02/03** — permisos y documentos | Hooks en `ServicioDeSolicitudes` y `ServicioDeDocumentos` |
| **RF-AUD-04/05** — roles, estado y contraseñas | Hooks en `ServicioDeAdministracion` y `ServicioDeContrasenas`, sin secretos |
| **RF-AUD-06** — historial inmutable | `AuditoriaDbContext` (rechaza `Modified`/`Deleted`) + `AuditoriasController` (sólo `GET`) |
| **RF-AUD-07** — filtros y acceso Admin | `ServicioDeAuditoria.ConsultarAsync` + `GET /auditoria` |
| **RF-NEG-03/04/05** — máquina de estados | `docs/maquina-de-estados.md` + `src/Biblioteca.Biblioteca/Prestamos/` |
| RF-NEG-01 — las relaciones existen en el modelo de datos, no sólo en el diagrama | `BibliotecaDbContext.cs` + `tests/Biblioteca.Biblioteca.Tests/RelacionesDelModeloTests.cs` |
| **RF-DOC-01..04** — subir, listar, descargar, eliminación lógica | `src/Biblioteca.Documentos/ServicioDeDocumentos.cs` + `DocumentosController.cs` (§6.22) |
| RF-DOC-01..04 — comprobación automática | `tests/Biblioteca.Documentos.Tests/ServicioDeDocumentosTests.cs` (18 pruebas, RD-12) |
| **RF-DOC-05 / RD-09** — archivos y base sobreviven a `down` sin `-v` | Volúmenes con nombre `documentos` y `datos-sql` en `docker-compose.yml` (§6.22e) |
| **RD-06 (documentos)** — dueño o Administrador, rechazo explícito | `ServicioDeDocumentos` (`DescargarAsync`, `ListarAsync`) + `PoliticaDeOperaciones` |
| **RD-07 (documentos)** — todo rechazo es controlado | `ServicioDeDocumentos` + `ManejadorDeExcepciones` (§6.22) |
| **Multa con API externa** — la tasa del día para el préstamo perdido | Puerto `IProveedorDeTasaDeCambio` en la pieza de negocio; cliente HTTP en `src/Biblioteca.Api/Integraciones/ClienteDeTasaDeCambio.cs` (§6.19a, [«API externa»](#api-externa)) |
| **`correo.consultarCola`** — leer la cola, sólo Administrador | `src/Biblioteca.Correo/ConsultaDeCorreo.cs` + `CorreoController.cs` |
| **Siembra del primer Administrador** | `src/Biblioteca.Api/SiembraInicial.cs`, con credenciales por `Siembra__*` (RD-10) |
| RD-03 — el Core no depende del negocio | Sección 4 de este README; §6.2 lo comprueba también en el modelo de datos |
| RD-07 — validación de entrada | `PoliticaDeContrasenas`, `EncolaCorreo` |
| RD-08 — errores sin filtrar | `ManejadorDeExcepciones` |
| RD-10 — sin secretos versionados | `.gitignore`, `.env.example`, `appsettings.json` |
| RD-11 — un solo criterio de reloj | `TimeProvider`, registrado en `Program.cs` |
| RD-12 — probar sin la aplicación completa | Las 4 series en `tests/` |

### Documentos

| Documento | Qué contiene |
|---|---|
| [`docs/diseno-de-componentes.md`](docs/diseno-de-componentes.md) | Mapa de componentes, reglas de dependencia, decisiones justificadas, qué NO incluye cada uno |
| [`docs/maquina-de-estados.md`](docs/maquina-de-estados.md) | Estados, transiciones permitidas y prohibidas, diagrama |
| [`docs/criterios-notificaciones-reportes.md`](docs/criterios-notificaciones-reportes.md) | Criterios de aceptación de la Práctica 5, escritos antes del código |
| [`docs/bitacora-asignacion-4.md`](docs/bitacora-asignacion-4.md) | Bitácora de la Asignación 4: decisiones, errores del agente y correcciones |
| [`docs/evidencia-asignacion-4.md`](docs/evidencia-asignacion-4.md) | Evidencia de build, pruebas y `/salud` de la Asignación 4 |
| [`.env.example`](.env.example) | Todas las variables de entorno con valores de ejemplo que arrancan la composición. **Sin secretos reales**: la clave de la API externa va aparte. |
| [`Dockerfile`](Dockerfile) / [`docker-compose.yml`](docker-compose.yml) | Imagen multi-etapa y composición de un comando (ver «Contenedor») |
| [`frontend/`](frontend/) | Cliente React que consume la API real; el `Dockerfile` compila su build y lo copia a `wwwroot` (ver «Frontend») |

---

## 8. Qué NO incluye esta práctica

Para que quede claro que es alcance, y no omisión:

| Fuera de alcance | Cuándo entra |
|---|---|
| ~~Auditoría persistente (RF-AUD-*)~~ | Ya entregada en la Asignación 4 (§6.25) |
| ~~Registros de auditoría de RF-CA-08, RF-CA-13 y RF-CA-20~~ | Ya entregados en la Asignación 4 (§6.25) |
| Gestión de permisos **de documentos** (RF-CA-16 *del Core*, pieza 2 — no confundir con el enlace de un solo uso) | Semanas 6-8 |
| ~~Auditoría de las operaciones de documentos (RF-DOC-06)~~ | Ya entregada en la Asignación 4 (§6.25) |

### Endpoints disponibles ahora

| Método | Ruta | Autenticación | Propósito |
|---|---|---|---|
| `GET` | `/salud` | Ninguna | Comprobación de vida del servicio |
| `POST` | `/usuarios/registro` | Ninguna | Alta de cuenta; queda inactiva hasta abrir el enlace |
| `GET` | `/usuarios/activar?token=…` | Ninguna | Apertura del enlace de un solo uso |
| `POST` | `/usuarios/reenviar-activacion` | Ninguna | Reenvío del enlace, sin revelar qué correos existen |
| `POST` | `/sesion/iniciar` | Ninguna | Inicia sesión y entrega la credencial (RF-CA-03, 15, 19) |
| `GET` | `/sesion/yo` | Credencial de sesión | Usuario autenticado y su rol (RF-CA-07) |
| `POST` | `/sesion/cerrar` | Credencial de sesión | Cierra la sesión e invalida la credencial (RF-CA-18) |
| `GET` | `/socios/mio` | Credencial de sesión | Datos del socio propio; lo crea de forma idempotente si aún no existe |
| `GET` | `/socios` | Credencial de sesión, rol Administrador | Lista los socios con su número, alta, estado y cupos |
| `POST` | `/contrasenas/recuperacion` | Ninguna | Pide un código de un solo uso, sin revelar qué correos existen (RF-CA-09, 10) |
| `GET` | `/contrasenas/recuperacion?codigo=…` | Ninguna | Abre el enlace del correo; comprueba el código **sin gastarlo** (RF-CA-10) |
| `POST` | `/contrasenas/restablecer` | Ninguna | Define la contraseña con el código y cierra las sesiones (RF-CA-11, 12) |
| `POST` | `/contrasenas/propia` | Credencial de sesión | Cambia la contraseña indicando la actual (RF-CA-22) |
| `POST` | `/usuarios/restablecer-contrasena` | Credencial de sesión, rol Administrador | Restablecimiento forzado; mata la contraseña anterior (RF-CA-13) |
| `GET` | `/usuarios` | Credencial de sesión, rol Administrador | Lista los usuarios con su rol y su estado, sin hashes ni tokens (RF-CA-21) |
| `POST` | `/usuarios/cambiar-rol` | Credencial de sesión, rol Administrador | Sustituye el rol de un usuario y cierra sus sesiones (RF-CA-08) |
| `POST` | `/usuarios/desactivar` | Credencial de sesión, rol Administrador | Desactiva la cuenta y mata sus credenciales (RF-CA-20) |
| `POST` | `/usuarios/reactivar` | Credencial de sesión, rol Administrador | Reactiva la cuenta; no devuelve sus sesiones ni levanta el bloqueo (RF-CA-20) |
| `POST` | `/solicitudes` | Credencial de sesión, Estándar o Administrador | Crear solicitud de permiso (RF-GP-01) |
| `GET` | `/solicitudes/pendientes` | Credencial de sesión, rol Administrador | Listar solicitudes pendientes (RF-GP-02) |
| `GET` | `/solicitudes/mias` | Credencial de sesión, Estándar o Administrador | Listar mis solicitudes (RF-GP-02) |
| `POST` | `/solicitudes/aprobar` | Credencial de sesión, rol Administrador | Aprobar solicitud, registra quién/cuándo y aplica permiso automáticamente (RF-GP-03, 05, 07) |
| `POST` | `/solicitudes/rechazar` | Credencial de sesión, rol Administrador | Rechazar con motivo (RF-GP-04, 07) |
| `GET` | `/catalogo/recursos?texto=…&soloDisponibles=…` | Credencial de sesión | Recursos activos con total de copias y disponibles; filtro por título, autor, ISBN o género |
| `GET` | `/catalogo/recursos/{recursoId}/ejemplares` | Credencial de sesión | Copias del recurso con su disponibilidad derivada de los préstamos vivos |
| `GET` | `/prestamos/mios?estado=…` | Credencial de sesión | Préstamos del socio autenticado, con filtro opcional por estado |
| `GET` | `/prestamos?estado=…` | Credencial de sesión, rol Administrador | Todos los préstamos para aprobar, rechazar o declarar perdidos |
| `POST` | `/prestamos/solicitar` | Credencial de sesión, Estándar o Administrador | Pedir un ejemplar en préstamo; nace en `Solicitado` (RF-NEG-02) |
| `POST` | `/prestamos/solicitar-especial` | Credencial de sesión + permiso `prestamos.especial` | Préstamo especial con cupo extendido (RF-NEG-02, RF-NEG-09) |
| `POST` | `/prestamos/aprobar` | Credencial de sesión, rol Administrador | Entregar el ejemplar; pasa a `Activo` con fecha límite (RF-NEG-02) |
| `POST` | `/prestamos/rechazar` | Credencial de sesión, rol Administrador | Rechazar la solicitud con motivo (RF-NEG-02) |
| `POST` | `/prestamos/devolver` | Credencial de sesión, Estándar o Administrador | Registrar la devolución; el ejemplar vuelve a estar disponible (RF-NEG-02) |
| `POST` | `/prestamos/declarar-perdido` | Credencial de sesión, rol Administrador | Declarar la pérdida y calcular la multa con la tasa del día ([API externa](#api-externa), §6.19a) |
| `POST` | `/documentos` | Credencial de sesión | Subir un archivo multipart; registra nombre, tipo, tamaño, fecha y quién (RF-DOC-01) |
| `GET` | `/documentos` | Credencial de sesión | Listar los propios (todos los vivos si es Administrador) (RF-DOC-02) |
| `GET` | `/documentos/descargar?id=…` | Credencial de sesión | Descargar; sólo el dueño o un Administrador (RF-DOC-03) |
| `POST` | `/documentos/eliminar` | Credencial de sesión | Eliminación lógica del propio documento (RF-DOC-04) |
| `GET` | `/correo/cola` | Credencial de sesión, rol Administrador | Leer los últimos correos encolados con su cuerpo (soporte de revisión en contenedor) |
| `GET` | `/notificaciones` | Credencial de sesión | Bandeja propia, con `tipo`, `cuerpo`, `leida` y `creadaEn` (RF-NOT-04) |
| `POST` | `/notificaciones/{id}/leer` | Credencial de sesión | Marcar como leída sólo una notificación propia (RF-NOT-05) |
| `POST` | `/notificaciones/correo/desactivar` | Credencial de sesión | Apagar el canal de correo del usuario (RF-NOT-07) |
| `POST` | `/notificaciones/correo/activar` | Credencial de sesión | Volver a encolar correo al usuario (RF-NOT-07) |
| `GET` | `/reportes/solicitudes-por-estado?desde=…&hasta=…` | Credencial de sesión | Filas `{estado, total}`; el Estándar ve sólo las suyas (RF-REP-01, 04) |
| `GET` | `/reportes/puntualidad-por-editorial?desde=…&hasta=…` | Credencial de sesión | Filas `{editorial, total, aTiempo, porcentajeATiempo}` (RF-REP-02..05) |
| `GET` | `/auditoria?usuarioId=…&entidad=…&desde=…&hasta=…` | Credencial de sesión, rol Administrador | Historial inmutable filtrable; no hay endpoints de edición ni borrado (RF-AUD-06, 07) |

Las tres acciones de registro, `POST /sesion/iniciar` y las tres de recuperación son públicas
a propósito: todavía no hay identidad que exigir. Es el mismo tratamiento que recibe `/salud`
en el guard de arranque (`ValidarOperacionesDeclaradasConvention` exceptúa las acciones
`[AllowAnonymous]`), y no es una excepción a RF-CA-05 sino su caso honesto. Todas las demás
acciones del sistema siguen declarando su operación **y son evaluadas en cada petición** (§6.10).

**El primer Administrador.** Un endpoint que promoviera a Administrador sería la vía más
corta para que cualquiera se autoasignara el rol, así que no existe. En la composición, el
primer Administrador se **siembra al arrancar** (sólo con la base vacía) desde las variables
`Siembra__Admin*` del `.env`, junto con un socio de demostración: ver
[`SiembraInicial.cs`](src/Biblioteca.Api/SiembraInicial.cs) y la sección
[«Contenedor»](#contenedor). En local, sin siembra, se nombra una vez sobre la base (§6.20) y
a partir de ahí se usa `POST /usuarios/cambiar-rol`.

---

## Frontend

El cliente web vive en [`frontend/`](frontend/) y consume la **API real**, no datos de
demostración. Está hecho con **React 19**, **Vite**, **TypeScript**, **TanStack Query**,
**React Router**, **React Hook Form + Zod** y **Tailwind CSS**. Usa la misma credencial
`Authorization: Bearer <token>`, respeta los roles y habla JSON en `camelCase`.

La API **no publica CORS**: en desarrollo el proxy de Vite evita el problema de origen y en
la entrega el build se sirve desde la propia API, en el mismo puerto 8080.

### Desarrollo

1. Arranca la API en el 8080, como en [§2](#2-puesta-en-marcha).
2. Instala y arranca el cliente:

```powershell
npm ci --prefix frontend
npm run dev --prefix frontend
```

Vite queda en `http://localhost:5173` y reenvía `/api/*` a `http://localhost:8080`,
quitando el prefijo `/api`. El prefijo es deliberado: evita que rutas del cliente como
`/catalogo` o `/mis-prestamos` se confundan con las de la API al refrescar una página. El
5173 es sólo del servidor de desarrollo local; no se publica en la composición.

### Entrega en el 8080

El `Dockerfile` tiene una etapa Node que ejecuta `npm ci` y `npm run build`, y copia
`frontend/dist` a `wwwroot` de la imagen final. Al levantar la composición, la aplicación
completa queda en **http://localhost:8080**:

```powershell
copy .env.example .env
docker compose up -d --build
```

`Program.cs` sirve los archivos estáticos y, cuando existe `wwwroot/index.html`, redirige las
rutas del cliente a `index.html` para que un refresco en `/catalogo` o `/mis-prestamos` no
devuelva 404. Las rutas del cliente evitan los nombres que la API ya ocupa en la raíz
(`/prestamos`, `/notificaciones`, `/documentos`). Si el build no existe, la API sigue
funcionando igual para las pruebas y para el desarrollo con Vite.

Para probar el build localmente sin Docker:

```powershell
npm run build --prefix frontend
Copy-Item -Recurse -Force frontend/dist src/Biblioteca.Api/wwwroot
dotnet run --project src/Biblioteca.Api
```

`src/Biblioteca.Api/wwwroot/` es un artefacto generado y no se versiona.

### Qué incluye la interfaz

- Registro, activación por enlace, inicio y cierre de sesión, recuperación y cambio de
  contraseña.
- Catálogo con búsqueda, filtro de disponibilidad y solicitud de préstamo normal o especial.
- Préstamos propios con devolución; vista administrativa para aprobar, rechazar y declarar
  pérdidas con su multa.
- Solicitudes de permiso propias y bandeja administrativa para aprobarlas o rechazarlas.
- Socios, usuarios, roles, activación/desactivación y restablecimiento forzado.
- Bandeja de notificaciones, preferencia del canal de correo, documentos, reportes de
  solicitudes y puntualidad, auditoría y cola de correo de sólo lectura.
- Perfil con la inscripción de socio y el cambio de contraseña propia.

La protección de rutas está en `frontend/src/componentes/RutaProtegida.tsx`; el token se
guarda en `localStorage` y un `401` lo borra y devuelve al acceso. La navegación se adapta al
rol, pero **el servidor sigue siendo la autoridad**: cada acción pasa por
`[RequiereOperacion]`.

Para comprobar que compila y que el linter no encuentra errores:

```powershell
npm run build --prefix frontend
npm run lint --prefix frontend
```

---

## Contenedor

Todo el proyecto —API y base de datos— levanta con **un solo comando**, sin SQL Server local
ni pasos manuales. Las migraciones se aplican al arrancar y, si la base está vacía, se siembran
los datos de demostración.

```powershell
# 1. Copia la plantilla de configuración (una vez, tras clonar):
copy .env.example .env

# 2. Levanta todo:
docker compose up --build
```

- La API queda en **http://localhost:8080** (`GET /salud` responde `{"estado":"ok",...}`).
- **Sólo la API publica puerto.** La base de datos no se expone: la API le habla por el
  nombre de servicio `db`, dentro de la red de la composición, nunca por `localhost`.
- La API no arranca hasta que la base acepta conexiones (healthcheck de `db`), y el proceso
  corre **sin privilegios de root**.

Con la plantilla sin tocar, los comandos de arriba funcionan tal cual: los valores de ejemplo
de `.env.example` hacen que la composición arranque completa.

### Credenciales sembradas (sólo la primera vez, con la base vacía)

| Cuenta | Correo | Contraseña | Qué es |
|---|---|---|---|
| Administrador | `admin@biblioteca.local` | `Admin2026` | El primer **Administrador**, ya activo y también socio de la biblioteca |
| Socio de demostración | `demo@biblioteca.local` | `Demo2026` | **Estándar**, activo y también socio de la biblioteca |

Ambas llegan por las variables `Siembra__*` del `.env` (RD-10): nunca están en el código. Con
la plantilla sin tocar son éstas; si cambias `Siembra__*` antes del primer arranque, se siembran
las tuyas. Arrancar dos veces no duplica nada, y una base con datos ya existentes no se toca.

También se siembra un catálogo mínimo para operar el negocio:

| Dato | Valor |
|---|---|
| Recurso | *Clean Code*, Robert C. Martin — costo de reposición **45 USD** (alimenta la multa del préstamo perdido) |
| Ejemplar `DEMO-1` | `22222222-2222-2222-2222-222222222222` |
| Ejemplar `DEMO-2` | `33333333-3333-3333-3333-333333333333` |

Hay **dos** ejemplares a propósito: el flujo de préstamos del revisor deja el ejemplar ocupado
(la multa rechazada de `declarar-perdido` no cambia el estado del préstamo), así que el segundo
permite repetir el flujo sin reiniciar la base.

### Detener

```powershell
docker compose down          # detiene y destruye los contenedores; base y documentos SOBREVIVEN
docker compose down -v       # además destruye los volúmenes: base y documentos se PIERDEN
```

### Persistencia (RF-DOC-05, RD-09)

Los archivos subidos viven en el volumen con nombre `documentos` y la base en `datos-sql`,
fuera de los contenedores. Después de `docker compose down` **sin** `-v` y un `up`
posterior, un documento subido antes sigue descargándose y los usuarios siguen iniciando
sesión. `down -v` es el reinicio completo: al volver a levantar, la siembra corre otra vez.

### El correo, en el contenedor

No hay SMTP en la composición: el correo se **encola** (RF-NOT-08) y el Administrador lo lee
en `GET /correo/cola`. Ahí viajan el **enlace de activación** y el **código de recuperación**,
en el cuerpo del mensaje. Sin esa consulta no habría forma de completar el registro dentro del
contenedor, porque la base no publica puertos.

El procesador de la cola está en el perfil `correo`; **no publica puerto** y no arranca con
`up` normal:

```powershell
docker compose --profile correo run --rm enviador
```

Cada ejecución aumenta `intentos` de los pendientes. Tras `Correo__MaximoIntentos` (3 por
defecto) la fila pasa a `Fallido` con `ultimoError` y no se vuelve a intentar (RF-NOT-10).
Para provocar el fallo sin SMTP real, sobrecarga la configuración en la propia ejecución:

```powershell
docker compose --profile correo run --rm `
  -e Correo__Host=127.0.0.1 -e Correo__Puerto=9 -e Correo__UsarSsl=false enviador
```

El comando anterior usa valores de prueba; **no copies ni pegues valores de `.env`**.

### Revisión acumulada (flujo del revisor, con curl)

Arranca la composición y ejecuta en orden. Guarda los tokens de cada `sesion/iniciar`.
Los pasos son los seis frentes de la revisión acumulada, más documentos y la API externa.

```powershell
$base = "http://localhost:8080"

# --- 1. Activacion por correo ---------------------------------------------------
curl.exe -s -X POST $base/usuarios/registro -H "Content-Type: application/json" -d '{\"nombre\":\"Revisor\",\"correo\":\"revisor@ejemplo.org\",\"contrasena\":\"Revisor2026\"}'
# -> 202 {"mensaje":"Cuenta registrada. Revisa tu correo para activarla."}

# Inicia sesion como Administrador sembrado y mira la cola: el enlace esta en el cuerpo.
curl.exe -s -X POST $base/sesion/iniciar -H "Content-Type: application/json" -d '{\"correo\":\"admin@biblioteca.local\",\"contrasena\":\"Admin2026\"}'
$admin = "<token de arriba>"
curl.exe -s "$base/correo/cola" -H "Authorization: Bearer $admin"
# -> abre el enlace http://localhost:8080/usuarios/activar?token=... del correo mas reciente

# --- 2. Inicio y cierre de sesion ----------------------------------------------
curl.exe -s -X POST $base/sesion/iniciar -H "Content-Type: application/json" -d '{\"correo\":\"revisor@ejemplo.org\",\"contrasena\":\"Revisor2026\"}'
$revisor = "<token>"
curl.exe -s $base/sesion/yo -H "Authorization: Bearer $revisor"              # -> 200, datos y rol
curl.exe -s -X POST $base/sesion/cerrar -H "Authorization: Bearer $revisor" # -> 204
curl.exe -s $base/sesion/yo -H "Authorization: Bearer $revisor"              # -> 401: ya no sirve

# --- 3. Un Estandar NO entra en una operacion de Administrador -----------------
curl.exe -s $base/usuarios -H "Authorization: Bearer $revisor"               # -> 403 (RD-06)
curl.exe -s $base/usuarios -H "Authorization: Bearer $admin"                 # -> 200, el listado

# --- 4. Recuperacion de contrasena ----------------------------------------------
curl.exe -s -X POST $base/contrasenas/recuperacion -H "Content-Type: application/json" -d '{\"correo\":\"revisor@ejemplo.org\"}'
# el codigo llega en el ultimo correo de la cola (plantilla "recuperacion"); copialo del cuerpo
$cola = curl.exe -s "$base/correo/cola" -H "Authorization: Bearer $admin" | ConvertFrom-Json
$codigo = [regex]::Match(($cola | Where-Object plantilla -eq "recuperacion" | Select-Object -First 1).cuerpo, "codigo=([A-Za-z0-9_-]+)").Groups[1].Value
curl.exe -s "$base/contrasenas/recuperacion?codigo=$codigo"                 # -> 200, lo comprueba sin gastarlo
curl.exe -s -X POST $base/contrasenas/restablecer -H "Content-Type: application/json" -d ('{\"codigo\":\"' + $codigo + '\",\"contrasenaNueva\":\"NuevaClave2026\"}')
# -> 200; inicia sesion con la contrasena nueva

# --- 5. Gestion de permisos completa --------------------------------------------
curl.exe -s -X POST $base/solicitudes -H "Authorization: Bearer $revisor" -H "Content-Type: application/json" -d '{\"operacion\":\"usuarios.listar\"}'
# -> 202, la solicitud nace Pendiente; apunta su id
curl.exe -s $base/solicitudes/pendientes -H "Authorization: Bearer $admin"   # -> 200, la ve
curl.exe -s -X POST $base/solicitudes/aprobar -H "Authorization: Bearer $admin" -H "Content-Type: application/json" -d '{\"solicitudId\":\"<id>\"}'
# -> 200, Aplicada; con la MISMA sesion del revisor:
curl.exe -s $base/usuarios -H "Authorization: Bearer $revisor"              # -> 200 (antes 403)

# --- 6. Negocio: operacion valida y transicion prohibida ------------------------
curl.exe -s -X POST $base/sesion/iniciar -H "Content-Type: application/json" -d '{\"correo\":\"demo@biblioteca.local\",\"contrasena\":\"Demo2026\"}'
$demo = "<token>"
curl.exe -s -X POST $base/prestamos/solicitar -H "Authorization: Bearer $demo" -H "Content-Type: application/json" -d '{\"ejemplarId\":\"22222222-2222-2222-2222-222222222222\"}'
# -> 201, nace Solicitado; apunta su id
curl.exe -s -X POST $base/prestamos/aprobar -H "Authorization: Bearer $admin" -H "Content-Type: application/json" -d '{\"id\":\"<id>\"}'   # -> 200, Activo
curl.exe -s -X POST $base/prestamos/devolver -H "Authorization: Bearer $demo" -H "Content-Type: application/json" -d '{\"id\":\"<id>\"}'   # -> 200, Devuelto
curl.exe -s -X POST $base/prestamos/devolver -H "Authorization: Bearer $demo" -H "Content-Type: application/json" -d '{\"id\":\"<id>\"}'
# -> 422 prestamo.transicionProhibida: Devuelto es terminal, el estado NO cambia

# --- 7. La multa del prestamo perdido, con la API externa -----------------------
curl.exe -s -X POST $base/prestamos/solicitar -H "Authorization: Bearer $demo" -H "Content-Type: application/json" -d '{\"ejemplarId\":\"33333333-3333-3333-3333-333333333333\"}'
curl.exe -s -X POST $base/prestamos/aprobar -H "Authorization: Bearer $admin" -H "Content-Type: application/json" -d '{\"id\":\"<id>\"}'
curl.exe -s -X POST $base/prestamos/declarar-perdido -H "Authorization: Bearer $admin" -H "Content-Type: application/json" -d '{\"id\":\"<id>\",\"motivo\":\"Lo perdi\"}'
# sin clave valida en .env -> 422 controlado (ver «API externa»); con clave real -> 200 con la multa

# --- 8. Documentos ---------------------------------------------------------------
"hola mundo" | Out-File informe.txt
curl.exe -s -X POST $base/documentos -H "Authorization: Bearer $revisor" -F "archivo=@informe.txt"     # -> 201
curl.exe -s $base/documentos -H "Authorization: Bearer $revisor"                  # -> 200, el suyo
curl.exe -s "$base/documentos/descargar?id=<id>" -H "Authorization: Bearer $revisor" # -> 200, contenido
curl.exe -s "$base/documentos/descargar?id=<id>" -H "Authorization: Bearer $demo"   # -> 403, es ajeno
curl.exe -s -X POST $base/documentos/eliminar -H "Authorization: Bearer $revisor" -H "Content-Type: application/json" -d '{\"id\":\"<id>\"}'
# -> 200; ahora descargar ese id -> 404, igual que si nunca hubiera existido
```

> Si repites el flujo completo, el ejemplar `DEMO-1` queda ocupado por el préstamo de la
> prueba de transición prohibida: usa `DEMO-2`. No hace falta borrar volúmenes:
> `docker compose down` sin `-v` conserva base y documentos.

---

## Notificaciones

Esta sección se ejecuta **desde una base recién sembrada** (composición levantada con
`docker compose up --build` y sin datos previos). Las credenciales de abajo son las de
`.env.example`; si cambiaste `Siembra__*`, usa las tuyas.

Ayudantes comunes para todas las comprobaciones:

```powershell
$base = 'http://localhost:8080'

function Api {
    param([string]$Metodo, [string]$Ruta, [string]$Token, [object]$Cuerpo)
    $cabecera = @{ 'Content-Type' = 'application/json' }
    if ($Token) { $cabecera['Authorization'] = "Bearer $Token" }
    if ($null -eq $Cuerpo) {
        Invoke-RestMethod -Method $Metodo -Uri "$base$Ruta" -Headers $cabecera
    } else {
        Invoke-RestMethod -Method $Metodo -Uri "$base$Ruta" -Headers $cabecera `
            -Body ($Cuerpo | ConvertTo-Json -Compress)
    }
}

function Codigo {
    param([string]$Metodo, [string]$Ruta, [string]$Token, [object]$Cuerpo = @{})
    $cabecera = @{ 'Content-Type' = 'application/json' }
    if ($Token) { $cabecera['Authorization'] = "Bearer $Token" }
    try {
        (Invoke-WebRequest -Method $Metodo -Uri "$base$Ruta" -Headers $cabecera `
            -Body ($Cuerpo | ConvertTo-Json -Compress) -ErrorAction Stop).StatusCode
    } catch {
        [int]$_.Exception.Response.StatusCode
    }
}

$admin = (Api Post '/sesion/iniciar' $null @{ correo='admin@biblioteca.local'; contrasena='Admin2026' }).token
$demo  = (Api Post '/sesion/iniciar' $null @{ correo='demo@biblioteca.local'; contrasena='Demo2026' }).token
```

### Bandeja, leídas y eventos de solicitudes (RF-NOT-01..06)

```powershell
# 1. Crear solicitud: notifica a los Administradores, NO al solicitante.
$s = Api Post '/solicitudes' $demo @{ operacion = 'reportes.puntualidadPorEditorial' }
Api Get '/notificaciones' $admin | Where-Object referenciaId -eq $s.id | Format-List id,tipo,cuerpo,leida
Api Get '/notificaciones' $demo  | Where-Object referenciaId -eq $s.id   # debe estar vacío

# 2. Cada usuario ve SOLO las suyas; la bandeja distingue leídas de no leídas.
Api Get '/notificaciones' $admin | Select-Object id,tipo,leida
Api Get '/notificaciones' $demo  | Select-Object id,tipo,leida

# 3. Marcar como leída: la propia sí, la ajena no.
$mia   = (Api Get '/notificaciones' $demo  | Where-Object leida -eq $false | Select-Object -First 1).id
$ajena = (Api Get '/notificaciones' $admin | Select-Object -First 1).id
Codigo Post "/notificaciones/$mia/leer"   $demo   # 204/200
Codigo Post "/notificaciones/$ajena/leer" $demo   # 403/404
Api Get '/notificaciones' $demo | Where-Object id -eq $mia | Select-Object id,leida  # leida = true

# 4. Aprobar: el solicitante recibe 'solicitud.aprobada' con la misma referencia.
Api Post '/solicitudes/aprobar' $admin @{ solicitudId = $s.id }
Api Get '/notificaciones' $demo | Where-Object referenciaId -eq $s.id |
    Where-Object tipo -eq 'solicitud.aprobada' | Format-List

# 5. Rechazar: el cuerpo incluye literalmente el motivo.
$s2 = Api Post '/solicitudes' $demo @{ operacion = 'reportes.solicitudesPorEstado' }
Api Post '/solicitudes/rechazar' $admin @{ solicitudId = $s2.id; motivo = 'Cupo insuficiente' }
Api Get '/notificaciones' $demo | Where-Object tipo -eq 'solicitud.rechazada' |
    Select-Object -First 1 cuerpo   # contiene 'Cupo insuficiente'
```

### Evento del negocio: préstamo aprobado (RF-NOT-03)

No necesita la clave de la API de tasas: bastan los ejemplares sembrados `DEMO-1` y
`DEMO-2`. Si ya usaste `DEMO-1` en la revisión acumulada, cambia el identificador por
`33333333-3333-3333-3333-333333333333`.

```powershell
$prestamo = Api Post '/prestamos/solicitar' $demo `
    @{ ejemplarId = '22222222-2222-2222-2222-222222222222' }
Api Post '/prestamos/aprobar' $admin @{ id = $prestamo.id }

Api Get '/notificaciones' $demo |
    Where-Object tipo -eq 'prestamo.aprobado' |
    Where-Object referenciaId -eq $prestamo.id | Format-List

# Doble canal (RF-NOT-06): notificación interna + UN correo encolado al socio.
$cola = Api Get '/correo/cola?cantidad=50' $admin
$cola | Where-Object destinatario -eq 'demo@biblioteca.local' |
    Select-Object -First 1 asunto,cuerpo,estado,intentos
```

### Preferencia de correo (RF-NOT-07)

```powershell
function CorreosDeDemo {
    @(Api Get '/correo/cola?cantidad=50' $admin |
        Where-Object destinatario -eq 'demo@biblioteca.local').Count
}

$antes = CorreosDeDemo
Codigo Post '/notificaciones/correo/desactivar' $demo @{}   # 204/200

$s3 = Api Post '/solicitudes' $demo @{ operacion = 'reportes.puntualidadPorEditorial' }
Api Post '/solicitudes/aprobar' $admin @{ solicitudId = $s3.id }

$despues = CorreosDeDemo
"$antes / $despues"     # IGUALES: la notificación interna sí existe, no hay correo nuevo
Api Get '/notificaciones' $demo | Where-Object referenciaId -eq $s3.id |
    Where-Object tipo -eq 'solicitud.aprobada'               # una fila

Codigo Post '/notificaciones/correo/activar' $demo @{}       # restaurar
```

### Procesador de la cola y reintentos (RF-NOT-08..13)

El procesador es un comando, no un servicio con puerto:

```powershell
docker compose --profile correo run --rm enviador
```

Con SMTP real configurado en `.env`, el pendiente pasa a `Enviado`. Para provocar tres
fallos sin servidor SMTP, sobrecarga la configuración sólo en esas ejecuciones:

```powershell
1..4 | ForEach-Object {
    docker compose --profile correo run --rm `
        -e Correo__Host=127.0.0.1 -e Correo__Puerto=9 -e Correo__UsarSsl=false enviador
}
```

Tras la tercera ejecución la fila queda `Fallido` con `intentos = 3` y `ultimoError` no
vacío; la cuarta no la toca (RF-NOT-10). Compruébalo con la API, sin publicar la base:

```powershell
Api Get '/correo/cola?cantidad=50' $admin |
    Select-Object estado,intentos,ultimoError,enviadoEn | Format-Table -AutoSize
```

O, si quieres ver la fila directamente, sin copiar ningún valor de `.env`:

```powershell
docker compose exec -T db sh -c `
  '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q "SELECT Estado, Intentos, UltimoError FROM CorreoEnCola ORDER BY CreadoEn DESC"'
```

Ejecutar el enviador dos veces sobre un correo ya `Enviado` no cambia `estado`,
`intentos` ni `enviadoEn`, y no crea una segunda fila para el mismo evento (RF-NOT-12).

---

## Reportes

Mismos ayudantes `Api`, `Codigo`, `$admin` y `$demo` de la sección anterior. La siembra
de una base vacía incluye registros resueltos **hace 40 y hace 5 días**, de tres
editoriales y de dos usuarios (RF-REP-05).

### Solicitudes por estado (RF-REP-01, RF-REP-04)

```powershell
$hoy    = (Get-Date).ToUniversalTime()
$amplio = $hoy.AddDays(-60).ToString('yyyy-MM-dd')
$semana = $hoy.AddDays(-7).ToString('yyyy-MM-dd')
$fin    = $hoy.ToString('yyyy-MM-dd')

$solAdmin  = Api Get "/reportes/solicitudes-por-estado?desde=$amplio&hasta=$fin" $admin
$solDemo   = Api Get "/reportes/solicitudes-por-estado?desde=$amplio&hasta=$fin" $demo
$solAdmin | Format-Table   # Pendiente, Aprobada, Rechazada, Aplicada; total 1 cada una
$solDemo  | Format-Table   # tres filas: NO aparece la solicitud Pendiente del Admin
```

Cada fila tiene **sólo** `estado` y `total`: no hay `solicitudId` ni `solicitanteId`.
Con SQL, los totales coinciden con:

```powershell
docker compose exec -T db sh -c `
  '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q "SELECT Estado, COUNT(*) FROM SolicitudPermiso GROUP BY Estado"'
```

### Puntualidad por editorial (RF-REP-02, RF-REP-03, RF-REP-04)

```powershell
$punAdmin = Api Get "/reportes/puntualidad-por-editorial?desde=$amplio&hasta=$fin" $admin
$punDemo  = Api Get "/reportes/puntualidad-por-editorial?desde=$amplio&hasta=$fin" $demo
$punAdmin | Format-Table   # 3 filas: Prentice Hall, Editorial Norte, Editorial Sur
$punDemo  | Format-Table   # 2 filas: NO aparece Editorial Sur (préstamo del Admin)
```

Valores esperados en la base recién sembrada:

| Editorial | Total | ATiempo | PorcentajeATiempo |
|---|--:|--:|--:|
| Editorial Norte | 2 | 1 | 50 |
| Editorial Sur | 1 | 1 | 100 |
| Prentice Hall | 1 | 1 | 100 |

Cuatro préstamos resueltos se resumen en tres filas: es una agregación, no un listado.
Un préstamo cuenta como `aTiempo` cuando `resueltoEn <= fechaLimite`. Con SQL:

```powershell
docker compose exec -T db sh -c `
  '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -Q "SELECT r.Editorial, COUNT(*), SUM(CASE WHEN p.ResueltoEn<=p.FechaLimite THEN 1 ELSE 0 END) FROM Prestamo p JOIN Ejemplar e ON e.Id=p.EjemplarId JOIN Recurso r ON r.Id=e.RecursoId WHERE p.ResueltoEn IS NOT NULL AND p.FechaLimite IS NOT NULL GROUP BY r.Editorial"'
```

### Dos períodos, mismos datos (RF-REP-05)

```powershell
$solAmplio  = Api Get "/reportes/solicitudes-por-estado?desde=$amplio&hasta=$fin" $admin
$solSemana  = Api Get "/reportes/solicitudes-por-estado?desde=$semana&hasta=$fin" $admin
$punAmplio  = Api Get "/reportes/puntualidad-por-editorial?desde=$amplio&hasta=$fin" $admin
$punSemana  = Api Get "/reportes/puntualidad-por-editorial?desde=$semana&hasta=$fin" $admin

"$($solAmplio.Count) -> $($solSemana.Count)"   # 4 -> 2
"$($punAmplio.Count) -> $($punSemana.Count)"   # 3 -> 2: Prentice Hall queda fuera
```

Ambas respuestas difieren sin que se haya tocado la base entre llamadas. Un rango
invertido se rechaza con `400` y código `reporte.rangoInvalido`; sin sesión, `401`.
Ambos reportes admiten Estándar y Administrador, pero el Estándar sólo ve sus propios
registros (RD-06).

---

## API externa

El proyecto consume una API externa real con clave: **ExchangeRate-API** (endpoint v6,
`https://v6.exchangerate-api.com/v6/<clave>/latest/USD`), que entrega la tasa de cambio del
día.

**Dónde se usa el dato:** al declarar perdido un préstamo (`POST /prestamos/declarar-perdido`),
la multa se calcula como el costo de reposición del ejemplar en USD (45 USD en el recurso
demo) convertido a pesos dominicanos con la tasa USD→DOP del día. El cálculo vive en el
dominio (`ServicioDePrestamos.DeclararPerdidoAsync`) tras el puerto `IProveedorDeTasaDeCambio`;
la implementación HTTP (`ClienteDeTasaDeCambio`) vive en el host (RD-02) y la multa queda
congelada en el préstamo (§6.19a).

**La clave nunca está en el código, ni en la imagen, ni en el historial:**

- Llega por la variable de entorno `ApiTasaDeCambio__Clave`, que la composición lee del `.env`
  (copia de `.env.example`, que trae un valor de ejemplo que no sirve a propósito).
- `.gitignore` excluye `.env` y `.dockerignore` lo deja fuera de la imagen.
- La clave viaja en la ruta de la petición a esta API, por eso el cliente **nunca registra la
  URL** de la petición: una traza con la URL llevaría la clave.

**Sin clave o con la API caída, el rechazo es controlado y el resto funciona normal.**
Con la plantilla sin tocar (clave de ejemplo), `declarar-perdido` responde:

```json
{
  "title": "La multa no pudo calcularse: el servicio de tasas de cambio no está disponible. Inténtelo más tarde.",
  "status": 422,
  "codigo": "prestamo.tasaNoDisponible"
}
```

El préstamo **no cambia de estado** y `GET /salud`, documentos, préstamos y todo lo demás
siguen respondiendo. Es la respuesta real que produce el proyecto sin clave.

**Con una clave real** (regístrala gratis en <https://www.exchangerate-api.com>, pégala en
`ApiTasaDeCambio__Clave` del `.env` y reinicia la composición), la misma operación responde
`200` con la multa calculada y congelada en el préstamo:

```json
{
  "id": "…",
  "estado": "Perdido",
  "multaUsd": 45.00,
  "tasaUsada": 63.51,
  "multaDop": 2857.95,
  "multaCalculadaEn": "2026-11-11T01:00:00+00:00"
}
```

(Los valores de `tasaUsada` y `multaDop` dependen de la tasa del día.)

---

## Pruebas

Las suites de las piezas corren desde un clon limpio **sin base de datos** (RD-12), una por
invocación. `dotnet test` recibe **una sola** ruta de proyecto: pasarle dos rutas a la vez
falla con `MSB1008` y no ejecuta nada. Cada suite se lanza por separado:

```powershell
dotnet test tests/Biblioteca.Nucleo.Tests
dotnet test tests/Biblioteca.Identidad.Tests
dotnet test tests/Biblioteca.Permisos.Tests
dotnet test tests/Biblioteca.Documentos.Tests
dotnet test tests/Biblioteca.Biblioteca.Tests
dotnet test tests/Biblioteca.Notificaciones.Tests
dotnet test tests/Biblioteca.Correo.Tests
dotnet test tests/Biblioteca.Reportes.Tests
dotnet test tests/Biblioteca.Auditoria.Tests
```

Si quieres ejecutar todas las suites de pieza con un solo comando, usa el script, que las
recorre una por una:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\probar-asignacion-3.ps1
```

Ese comando corre las nueve suites de pieza sin base ni red (RD-12) y, si el entorno tiene
`ConnectionStrings__Biblioteca` y `Correo__UrlBasePublica` con SQL accesible desde el host,
añade `Biblioteca.Api.Tests`. Si no tiene esas variables, la omite con un aviso: la
verificación de la aplicación real está documentada en el [contenedor](#contenedor) con
`GET /salud`.

`Biblioteca.Api.Tests` levanta la aplicación de verdad y necesita SQL Server accesible y la
cadena de conexión en el entorno (`$env:ConnectionStrings__Biblioteca`, §2):

```powershell
dotnet test tests/Biblioteca.Api.Tests
```

| Serie | Pruebas | Qué cubren |
|---|---:|---|
| `Biblioteca.Nucleo.Tests` | 10 | Tipos de error, contrato de auditoría |
| `Biblioteca.Identidad.Tests` | 47 | Política de operaciones (RF-CA-05), guard de arranque, contraseñas (RF-CA-14), generación de tokens |
| `Biblioteca.Permisos.Tests` | 20 | Máquina de estados de solicitudes (RF-GP-01..07), transición válida y prohibida, auto-resolución, motivo obligatorio (RD-04, RD-12) |
| `Biblioteca.Documentos.Tests` | 18 | Manejador de documentos (RF-DOC-01..04): subir, listar sin ajenos, descargar dueño/Administrador, eliminación lógica, límite de tamaño (RD-07, RD-12) |
| `Biblioteca.Biblioteca.Tests` | 61 | Máquina de estados de préstamos (RF-NEG-03/04/05), transiciones prohibidas ejercitando la operación real y releyendo el estado persistido, condiciones de aprobación (socio activo, cupo, vencidos, ejemplar), dueño de la devolución, rechazo controlado (RD-07), 5 funcionalidades del negocio, multa del préstamo perdido con proveedor falso de tasas, integración real con Gestión de permisos (RD-12), lecturas de catálogo, préstamos propios/administrativos y creación idempotente del socio |
| `Biblioteca.Notificaciones.Tests` | 8 | Bandeja, destinos, doble canal y preferencia de correo (RF-NOT-01..07, RD-12) |
| `Biblioteca.Correo.Tests` | 9 | Cola, reclamación condicional, reintentos limitados y estado `Fallido` (RF-NOT-08..13, RD-12) |
| `Biblioteca.Reportes.Tests` | 7 | Agregaciones, ámbito del Estándar y dos períodos (RF-REP-01..05, RD-12) |
| `Biblioteca.Auditoria.Tests` | 15 | Eventos RF-AUD-01..05 con reloj y correo doblados, consulta Admin/Estándar, filtros e inmutabilidad (RD-12) |
| `Biblioteca.Api.Tests` | 113 | Arranque real contra SQL Server, barrido de RF-CA-05 sobre los controladores reales, registro y activación de extremo a extremo (RF-CA-01, 02, 14, 15, 16, 17), sesión de extremo a extremo (RF-CA-03, 07, 18, 19), contraseñas de extremo a extremo (RF-CA-09, 10, 11, 12, 13, 22), administración de usuarios de extremo a extremo (RF-CA-04, 06, 08, 20, 21), lecturas HTTP de catálogo, socio y préstamos, y la base pública de los enlaces del correo (`Correo__UrlBasePublica`) |
| **Total** | **308** | |

## Defectos

### Variante C (Práctica 2)

| Defecto | Prueba que lo detecta | Comportamiento que comprueba |
|---|---|---|
| 1 (Variante C) | `RF_GP_02_El_administrador_consulta_solo_solicitudes_pendientes` | `GET /solicitudes/pendientes` debe filtrar solo `Pendiente`; si se cambia a `Estado != Rechazada` devuelve aprobadas/aplicadas. |
| 2 (Variante C) | `RF_GP_06_Las_transiciones_solo_son_las_declaradas_en_la_tabla_unica` | `Aplicada → Aprobada` no está permitida; debe seguir fuera de la tabla única. |
| 3 (Variante C) | `RF_GP_03_Aprobar_luego_Aplicar_deja_la_solicitud_en_Aplicada_y_guarda_quien_y_cuando` | Al aprobar hay que aplicar el permiso automáticamente y pasar a `Aplicada`; si se elimina la llamada a `Aplicar`, no llega a `Aplicada`. |
| 4 (Variante C) | `RF_GP_06_No_se_puede_rechazar_una_solicitud_ya_aprobada` | No se puede rechazar una solicitud ya aprobada; si la condición pasa de `Pendiente` a `!= Aplicada`, sí se permitiría. |
| 5 (Variante C) | `RF_GP_01_Una_solicitud_nueva_nace_en_Pendiente` | Toda solicitud nace en `Pendiente` (`EstadosSolicitud.Inicial = Pendiente`); si nace en `Aprobada`, falla. |
| 6 (Variante C) | `RF_GP_07_Un_administrador_no_puede_rechazar_su_propia_solicitud` | Nadie resuelve su propia solicitud al rechazar; si se elimina esa verificación, falla. |

### Práctica 3

| Defecto | Prueba que lo detecta | Comportamiento que comprueba |
|---|---|---|
| 1 | `RF_NEG_04_Prohibida_Solicitado_a_Devuelto_se_rechaza_y_estado_persistido_no_cambia` | `Solicitado → Devuelto` está en prohibidas; si se agrega a `Permitidas` en `TransicionesPrestamo`, la transición pasa a permitirse y la prueba deja de ver el rechazo. |
| 2 | `RF_NEG_05_Desde_estado_terminal_no_sale_ninguna_transicion` | Desde `Devuelto` no se puede salir; si se elimina `Devuelto` de `EstadosPrestamo.Terminales`, la prueba detecta que el estado dejó de ser terminal. |
| 3 | `RF_NEG_04_Aprobar_rechaza_socio_inactivo_y_no_cambia_el_estado` / `RF_NEG_04_Aprobar_rechaza_cupo_agotado_y_no_cambia_el_estado` | `Solicitado → Activo` exige socio activo y cupo; si se elimina esa verificación en `ServicioDePrestamos.AprobarAsync`, el préstamo se aprueba sin cumplir la condición. |
| 4 | `Integracion_SolicitarEspecial_rechazado_sin_permiso_y_permitido_tras_aprobar_solicitud` | `SolicitarEspecial` depende de permiso aprobado por Gestión de Permisos; si se elimina la consulta a `IServicioDePermisos`, se permite sin aprobación y la primera cara de la prueba falla. |
