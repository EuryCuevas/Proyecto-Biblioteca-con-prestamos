# Evidencia de la Asignación 4 — Historial de auditoría

Comandos ejecutados en la raíz del repositorio. Las salidas se resumen sin secretos: no se
leyó `.env` ni se imprimieron valores de configuración sensible.

## 1. Compilación

```powershell
dotnet build Biblioteca.sln --nologo
```

Resultado:

```text
28 Advertencia(s)
0 Errores

Tiempo transcurrido 00:00:14.49
```

Las advertencias son `NU1902`/`NU1903` de `System.Security.Cryptography.Pkcs` 9.0.11,
presentes antes de esta entrega. No se añadieron paquetes NuGet.

## 2. Pruebas de la pieza afectada

```powershell
dotnet test tests/Biblioteca.Auditoria.Tests
```

Resultado:

```text
Correctas! - Con error: 0, Superado: 15, Omitido: 0, Total: 15
- Biblioteca.Auditoria.Tests.dll (net10.0)
```

Cobertura de los casos:

| Requisito | Prueba | Resultado |
|---|---|---|
| RF-AUD-01 | `ComprobarRegistroCompleto` aplicado a los ocho eventos | 8/8 |
| RF-AUD-02 | `AprobarSolicitud_...`, `RechazarSolicitud_...` | 2/2 |
| RF-AUD-03 | `SubirDocumento_...`, `EliminarDocumento_...` | 2/2 |
| RF-AUD-04 | `CambiarRol_...`, `DesactivarUsuario_...`, `ReactivarUsuario_...` | 3/3 |
| RF-AUD-05 | `RestablecerConCodigo_...`, `ForzarRestablecimiento_...` | 2/2 |
| RF-AUD-06 | `ModificarRegistro_...`, `BorrarRegistro_...`, `ControladorDeAuditoria_SoloExponeConsulta` | 3/3 |
| RF-AUD-07 | `ConsultarComoEstandar_...`, `ConsultarComoAdministrador_...`, `ConsultarConFiltrosInvalidos_...` | 3/3 |

## 3. Comando único de suites

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\probar-asignacion-3.ps1
```

Resultado resumido:

```text
== Biblioteca.Nucleo.Tests ==        Superado: 10, Total: 10
== Biblioteca.Identidad.Tests ==     Superado: 45, Total: 45
== Biblioteca.Permisos.Tests ==      Superado: 20, Total: 20
== Biblioteca.Documentos.Tests ==    Superado: 18, Total: 18
== Biblioteca.Biblioteca.Tests ==    Superado: 53, Total: 53
== Biblioteca.Notificaciones.Tests == Superado: 8, Total: 8
== Biblioteca.Correo.Tests ==        Superado: 9, Total: 9
== Biblioteca.Reportes.Tests ==      Superado: 7, Total: 7
== Biblioteca.Auditoria.Tests ==     Superado: 15, Total: 15
== Biblioteca.Api.Tests ==
Omitida: requiere ConnectionStrings__Biblioteca y Correo__UrlBasePublica con SQL accesible desde el host.

Todas las suites ejecutadas pasaron.
```

Total ejecutado: **185 pruebas**, 0 errores.

## 4. Aplicación real en contenedor

```powershell
docker compose ps --format 'table {{.Service}}\t{{.Status}}\t{{.Ports}}'
```

```text
SERVICE   STATUS                       PORTS
api       Up About an hour (healthy)   0.0.0.0:8080->8080/tcp, [::]:8080->8080/tcp
db        Up About an hour (healthy)   1433/tcp
```

El puerto `1433` aparece sólo dentro de la red de la composición; no está publicado en
el host. No se publicaron puertos nuevos.

```powershell
Invoke-WebRequest -Uri 'http://localhost:8080/salud' -UseBasicParsing
```

```text
ESTADO=200
{"estado":"ok","hora":"2026-11-30T03:28:44.2153584+00:00"}
```

No se ejecutó `docker compose down -v`, no se reinició la base y no se sembraron datos.

## 5. Estado de la entrega

- Cambios de la Asignación 4 confirmados en el commit indicado en el historial de Git.
- Tag `asignacion-4` creado sobre ese commit; `asignacion-3` permanece en
  `76779aef6e21090682f59e15f6ab31102f9cc918`.
- No se modificaron migraciones ya publicadas: la nueva migración de auditoría se añadió
  en `src/Biblioteca.Api/Migraciones/Auditoria/`.
