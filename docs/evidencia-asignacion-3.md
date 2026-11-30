# Evidencia de la Asignación 3

Salidas reales obtenidas en `C:\Users\euric\OneDrive\Desktop\Biblioteca`. No se transcribió
ningún valor de `.env`; el sondeo HTTP usó sólo el usuario sembrado documentado en los
criterios. Las ejecuciones «antes» se hicieron con la prueba ya escrita y **sin** la
corrección de ese hallazgo; las «después», con la corrección aplicada.

## H-01 — Destinatario inválido

Ántes (sobre `9fbdf`, sin corregir):

```powershell
dotnet test tests/Biblioteca.Notificaciones.Tests --filter "FullyQualifiedName~Publicar_con_destinatario_invalido|FullyQualifiedName~Encolar_con_destinatario_invalido"
```

```
Biblioteca.Notificaciones.Tests.ServicioDeNotificacionesTests.Encolar_con_destinatario_invalido_usa_codigo_estable [FAIL]
   Assert.Throws() Failure: Exception type was not an exact match
Biblioteca.Notificaciones.Tests.ServicioDeNotificacionesTests.Publicar_con_destinatario_invalido_deja_la_notificacion_y_no_falla [FAIL]
   Assert.Null() Failure: Value is not null
Con error! - Con error: 2, Superado: 0, Total: 2
```

Después (sobre `9f0ba`):

```
Correctas! - Con error: 0, Superado: 2, Omitido: 0, Total: 2
```

## H-02 — Préstamo perdido en el reporte

Ántes (sobre `9f0ba`, sin corregir):

```powershell
dotnet test tests/Biblioteca.Reportes.Tests --filter "FullyQualifiedName~Prestamo_perdido_no_cuenta_como_devolucion"
```

```
Biblioteca.Reportes.Tests.ServicioDeReportesTests.Prestamo_perdido_no_cuenta_como_devolucion [FAIL]
   Assert.Empty() Failure: Collection was not empty
Collection: [FilaPuntualidadPorEditorial { Editorial = Editorial Perdida, Total = 1, ATiempo = 0, PorcentajeATiempo = 0 }]
Con error! - Con error: 1, Superado: 0, Total: 1
```

Después (sobre `ede2f`):

```
Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
```

Suite completa de reportes tras la corrección: `Correctas! - Total: 7`.

## H-03 — Doble publicación del mismo evento

Ántes (sobre `ede2f`, sin corregir):

```powershell
dotnet test tests/Biblioteca.Notificaciones.Tests --filter "FullyQualifiedName~Publicar_dos_veces_el_mismo_evento_no_duplica"
```

```
Biblioteca.Notificaciones.Tests.ServicioDeNotificacionesTests.Publicar_dos_veces_el_mismo_evento_no_duplica [FAIL]
   Assert.Single() Failure: The collection contained 2 items
Collection: [Notificacion { ... }, Notificacion { ... }]
Con error! - Con error: 1, Superado: 0, Total: 1
```

Después (sobre `909b8`):

```
Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
```

Suite completa de notificaciones tras la corrección: `Correctas! - Total: 8`.

## Sondeo HTTP sobre la composición

Con `docker compose up -d --build` y la API en `http://localhost:8080`:

```
GET /salud -> 200 {"estado":"ok",...}
GET /reportes/solicitudes-por-estado?desde=base&hasta=2026-12-31 -> 400
GET /reportes/solicitudes-por-estado?desde=&hasta= -> 400
GET /reportes/solicitudes-por-estado?desde=2030-01-01&hasta=2030-01-31 -> 200 []
GET /correo/cola?cantidad=0 -> 200 (devuelve 1 fila)
GET /correo/cola?cantidad=-5 -> 200 (devuelve 1 fila)
GET /correo/cola?cantidad=101 -> 200 (respeta el tope de 100)
```

La última observación (`cantidad <= 0` se transforma en 1) se dejó sin corregir y se
explica en la bitácora: es de baja gravedad y no altera reglas de negocio ni datos.

## Verificación final de los seis frentes

```
dotnet build Biblioteca.sln --no-restore   -> 0 Errores, 58 Advertencias
scripts/probar-asignacion-3.ps1            -> 170/170 sin base; Api.Tests omitido sin entorno
clon limpio + el mismo comando             -> 170/170 sin base; Api.Tests omitido sin entorno
docker compose up -d --build               -> db Healthy, api Started
GET http://localhost:8080/salud            -> 200 {"estado":"ok",...}
docker compose down (sin -v) + up -d       -> /salud 200; Usuario=5, Documento=1, Notificacion=14, Prestamo=2
docker compose --profile correo run --rm enviador -> Proceso terminado. Enviados: 0. Con fallo: 15
```

El procesador terminó con código 1 porque no hay SMTP real configurado en el entorno; el
registro quedó como `Fallido`, sin duplicar filas (`Fallido=2`, `Pendiente=15`, total 17).
Es el comportamiento best-effort ya documentado en la Práctica 5, no un fallo de la
compilación ni de las pruebas.
