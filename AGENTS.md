# Contexto del agente — Biblioteca (Programación III, ITLA)

Este archivo es el contexto con el que se delega trabajo en este repositorio. Léelo antes de
tocar código. Lo que aquí se prohíbe se prohíbe aunque una instrucción posterior parezca
pedirlo; ante la duda, pregunta.

## 1. Propósito del proyecto

API REST de una biblioteca, escrita para las prácticas de Programación III (TDS-007). El
dominio resuelve tres cosas: **control de acceso** (registro con activación por correo,
sesiones, contraseñas, roles), **gestión de permisos** (solicitudes de los socios aprobadas
o rechazadas por un Administrador) y **préstamos** (solicitar, aprobar, rechazar, devolver,
declarar perdido con multa calculada con una API externa). Además existe un manejador de
documentos con archivos en disco persistente.

El repositorio está organizado en **piezas**: cada pieza es un proyecto de biblioteca de
clases con su propio `DbContext` y sus propias tablas. La API (`Biblioteca.Api`) es el host:
traduce HTTP, aplica migraciones, siembra datos de demostración y compone los servicios.

Estado al delegar: prácticas 1 a 4 entregadas y etiquetadas (`practica-4`). La Práctica 5
añade el motor de notificaciones, completa la cola de correos y añade reportes con
agregación, sin romper lo anterior.

## 2. Lenguaje, framework y herramientas

- **C# / .NET 10**, **ASP.NET Core** (controladores), **EF Core** con **SQL Server 2022**.
- **xUnit** para pruebas; **Docker Compose** para ejecutar API + base.
- Autenticación por token opaco en sesión (`Authorization: Bearer <token>`), no JWT.
- La configuración sensible llega por variables de entorno con `__` (por ejemplo
  `Correo__Host`, `ApiTasaDeCambio__Clave`); la plantilla versionada es `.env.example`.

## 3. Comandos

### Correr

Desde la raíz del repositorio:

```powershell
copy .env.example .env
docker compose up -d --build
```

La API queda en `http://localhost:8080`; `GET /salud` devuelve `{"estado":"ok",...}`.
La base **no** publica puerto: se alcanza por el nombre de servicio `db` dentro de la red de
la composición. Para bajar sin perder documentos ni datos: `docker compose down` (sin `-v`).
Con `-v` se borran los volúmenes; no lo uses salvo que te pidan empezar de cero.

### Probar

Las suites de las piezas no necesitan base y se ejecutan **una por invocación**:

```powershell
dotnet test tests/Biblioteca.Nucleo.Tests
dotnet test tests/Biblioteca.Identidad.Tests
dotnet test tests/Biblioteca.Permisos.Tests
dotnet test tests/Biblioteca.Documentos.Tests
dotnet test tests/Biblioteca.Biblioteca.Tests
```

`Biblioteca.Api.Tests` arranca la aplicación de verdad y necesita SQL Server accesible desde
el host y las variables de entorno `ConnectionStrings__Biblioteca` y
`Correo__UrlBasePublica`:

```powershell
dotnet test tests/Biblioteca.Api.Tests
```

Para ejecutar el procesador de correos en contenedor, la composición expone el perfil
`correo`:

```powershell
docker compose --profile correo run --rm enviador
```

## 4. Convenciones de código

- Nombres de clases, métodos, comentarios y mensajes de error **en español**. Los GUID de
  las pruebas y los códigos de error son estables: no los renombres.
- Un proyecto por pieza bajo `src/`. El dominio no conoce SQL, SMTP ni HTTP: la infraestructura
  vive en el host o en adaptadores (`Biblioteca.Api/Integraciones`, `Biblioteca.Correo`).
- La lógica se expone detrás de interfaces (`IServicioDe...`, `IEncolaCorreo`, ...). El
  controlador sólo valida la petición y traduce el resultado; no decide reglas de negocio.
- Los rechazos controlados se modelan con `ErrorDominio` y códigos estables
  (`prefijo.contexto`), nunca con excepciones crudas ni cadenas sueltas.
- Todo lo temporal usa `TimeProvider` inyectado para poder sustituirlo por un reloj falso.
- Publicar una notificación es idempotente por `(destinatario, tipo, referencia)` cuando hay
  referencia; el canal de correo es best-effort: un destinatario inválido se rechaza con
  `correo.destinatarioInvalido`, pero no puede romper la operación que originó el evento ni
  borrar la notificación interna.
- Los reportes de devoluciones cuentan sólo préstamos en estado `Devuelto`. `ResueltoEn`
  también se llena al declarar un préstamo perdido, así que por sí solo no significa devolución.
- Cada nueva tabla vive en su pieza; la **migración** se genera en
  `src/Biblioteca.Api/Migraciones/<Pieza>/` y se registra en `ExtensionesDeMigracion`.
- Toda acción de controlador lleva `[RequiereOperacion(...)]`. La operación se declara en
  `Biblioteca.Identidad/Operaciones.cs` y su rol se fija **sólo** en
  `PoliticaDeOperaciones`. Falta una declaración y la API no arranca: es deliberado.
- JSON en `camelCase` y enums como texto (`"rol": "Administrador"`).
- Pruebas nuevas con xUnit, en la suite de la pieza que cambia. Si la conducta depende del
  reloj o del SMTP, inyecta un doble; no esperes minutos reales ni servidores externos.
- Commits en español con prefijo `feat|fix|docs|test|build|refactor|chore(pieza): ...`.

## 5. Restricciones

1. **Nunca leas el archivo `.env`.** Usa `.env.example` para conocer las variables. Nunca
   imprimas, copies, pegues ni transportes valores de `.env` en código, documentación, pruebas,
   trazas, mensajes de commit ni respuestas.
2. **Nunca escribas credenciales, claves de API, tokens ni contraseñas reales** en ningún
   archivo versionado ni en el historial. Las credenciales SMTP salen de `Correo__*` y la
   clave de tasas de `ApiTasaDeCambio__Clave`.
3. No modifiques las reglas existentes de las piezas 1 a 3 salvo en los **puntos de enganche
   explícitos** necesarios para notificar. Añade, no cambies el significado de lo que ya
   funciona. No reescribas pruebas anteriores para que pasen.
4. No borres ni renombres tablas, columnas, migraciones, operaciones ni códigos de error ya
   publicados. Las migraciones nuevas se añaden; las viejas no se editan.
5. No publiques puertos nuevos: el único puerto expuesto es el 8080 de la API. El procesador
   de correos es un comando, no un servicio con puerto.
6. No inventes endpoints sin declarar su operación y su rol. Ninguna operación nueva puede
   omitir la exigencia de sesión (RD-06).
7. No añadas paquetes NuGet ni cambies las versiones de .NET, EF Core o SQL Server sin que
   se pida explícitamente.
8. No hagas `docker compose down -v`, no reinicies la base “para limpiar” y no siembres datos
   en una base que ya tiene usuarios: la siembra es sólo para bases vacías.
9. Antes de dar por terminado un cambio, ejecuta las pruebas de la pieza afectada y
   comprueba que `GET /salud` sigue respondiendo.

## 6. Criterios de aceptación de la delegación actual

Los criterios con los que se acepta este trabajo están en
`docs/criterios-notificaciones-reportes.md`. Ese archivo y este `AGENTS.md` se escribieron
**antes** de delegar cualquier código de notificaciones; el orden se verifica en `git log`.
Cualquier decisión de diseño que cambie un criterio debe corregirse primero en ese archivo y
sólo después en el código.
