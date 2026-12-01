# Máquina de estados del módulo de negocio — Biblioteca

**RF-NEG-02, RF-NEG-03, RF-NEG-04, RF-NEG-05, RF-NEG-06, RF-NEG-09, RD-04.**

> **Alcance de la Práctica 3.** La máquina ya no es sólo una declaración: las cinco
> funcionalidades del módulo están implementadas en `ServicioDePrestamos`, expuestas por
> `PrestamosController`, protegidas con `[RequiereOperacion(...)]` y cubiertas por pruebas que
> llaman a la operación real y comprueban el estado persistido. Las transiciones siguen
> declaradas en un único lugar (`TransicionesPrestamo`), pero ahora el servicio aplica además
> las condiciones de negocio y la regla de dueño de la devolución.

---

## 1. Entidad y atributo de estado

El préstamo es la entidad central del módulo de negocio.

| Atributo | Tipo | Notas |
|---|---|---|
| `Id` | `Guid` | Identificador del préstamo |
| `SocioId` | `Guid` | Socio que solicita; es el dueño del préstamo |
| `EjemplarId` | `Guid` | Ejemplar concreto que se presta |
| `Estado` | `EstadoPrestamo` | **Atributo de estado**, regido por la tabla de abajo |
| `SolicitadoEn` | `DateTimeOffset` (UTC) | Instante de la solicitud |
| `EntregadoEn` | `DateTimeOffset?` (UTC) | Instante de la entrega del ejemplar |
| `ResueltoEn` | `DateTimeOffset?` (UTC) | Instante en que llega a un estado terminal |
| `FechaLimite` | `DateTimeOffset?` (UTC) | Fecha límite de devolución acordada |
| `Motivo` | `string?` | Motivo cuando se rechaza o se declara perdido |
| `MultaUsd`, `TasaUsada`, `MultaDop`, `MultaCalculadaEn` | varios | Multa congelada al declarar el préstamo perdido |

En SQL Server el estado se persiste como `NVARCHAR(20)` con la restricción `CK_Prestamo_Estado`,
no como entero: así el estado es legible directamente en SSMS y en los reportes.

---

## 2. Estados (RF-NEG-03)

Declarados **en un solo lugar del código**: `EstadosPrestamo` (la tabla canónica) y el
enum `EstadoPrestamo` (la representación en C#). Son cinco, dentro del rango de 3 a 5 que
exige el requisito.

| Estado | Significado | Terminal |
|---|---|---|
| `Solicitado` | El socio lo pidió y espera respuesta. **Estado inicial.** | No |
| `Activo` | El ejemplar fue entregado al socio. | No |
| `Devuelto` | El ejemplar volvió a la biblioteca. | **Sí** |
| `Rechazado` | Se denegó la petición. | **Sí** |
| `Perdido` | El ejemplar se declaró extraviado. | **Sí** |

**Estado inicial:** `Solicitado`.
**Estados terminales (RF-NEG-05):** `Devuelto`, `Rechazado`, `Perdido` — tres, y de cada
uno no sale ninguna transición.

---

## 3. Transiciones permitidas (RF-NEG-04)

| Desde | Hacia | Quién | Condición aplicada en el código |
|---|---|---|---|
| `Solicitado` | `Activo` | Administrador | El socio existe y está activo; no supera `LimitePrestamosSimultaneos` ni `LimitePrestamosVencidos`; el ejemplar no está retirado y no lo retiene otro préstamo vivo. |
| `Solicitado` | `Rechazado` | Administrador | El Administrador rechaza una solicitud pendiente y registra un motivo no vacío. |
| `Activo` | `Devuelto` | Estándar (dueño) | El usuario que ejecuta la operación es el `SocioId` del préstamo; el ejemplar vuelve a quedar disponible. |
| `Activo` | `Perdido` | Administrador | El Administrador registra el motivo, existe costo de reposición y hay tasa de cambio disponible para congelar la multa. |

Cualquier combinación que no esté en esta tabla **se rechaza**. No hay transición
«por defecto»: la lista es exhaustiva.

### 3.1 Condiciones que el código comprueba de verdad

- **Aprobar:** `ServicioDePrestamos.AprobarAsync` carga el socio y el ejemplar antes de cambiar
  el estado. Rechaza con `prestamo.socioInactivo`, `prestamo.cupoAgotado`,
  `prestamo.prestamosVencidos`, `prestamo.ejemplarNoDisponible` o `prestamo.socioNoExiste`.
  El cupo se cuenta sobre los préstamos vivos del socio, excluyendo el que se está aprobando.
  La deuda no se guarda como columna: el bloqueo por atraso se representa con
  `LimitePrestamosVencidos`, comparando `FechaLimite` con el reloj del servicio.
- **Rechazar:** exige motivo; sin él se rechaza con `prestamo.motivoRequerido` y el estado
  sigue `Solicitado`.
- **Devolver:** compara `prestamo.SocioId` con el usuario de la sesión. Si no coincide,
  responde `403` con `prestamo.noEsDueno` y **no toca el estado**. La política de operaciones
  permite la operación a ambos roles, pero el dueño se verifica en el dominio; un
  Administrador que no sea el socio tampoco puede devolver un préstamo ajeno.
- **Declarar perdido:** exige motivo, costo de reposición y tasa; si falta la tasa, rechaza
  con `prestamo.tasaNoDisponible` y no cambia el estado.
- **Solicitar:** exige socio activo y ejemplar no retirado, y deriva la disponibilidad de los
  préstamos vivos (`Solicitado` o `Activo`).
- **Solicitar especial:** además de lo anterior, exige el permiso `prestamos.especial`
  aprobado por Gestión de Permisos; si no lo tiene, rechaza con
  `prestamo.permisoRequerido`.

Todos los rechazos son `ExcepcionDominio` con código estable; el controlador los traduce a
`ProblemDetails` (RD-07, RD-08). Ninguna operación decide reglas en el controlador.

---

## 4. Transiciones prohibidas (RF-NEG-04)

Declaradas explícitamente, no sólo ausentes de la tabla anterior.

| Desde | Hacia | Por qué se prohíbe |
|---|---|---|
| `Solicitado` | `Devuelto` | No se puede devolver un préstamo que nunca llegó a entregarse. |
| `Devuelto` | `Activo` | Un préstamo devuelto es terminal: el ejemplar se presta de nuevo creando **otro** préstamo. |
| `Rechazado` | `Activo` | Un rechazo no se revierte; el socio debe crear una solicitud nueva. |
| `Perdido` | `Activo` | Un préstamo perdido es terminal; sólo se cierra con el pago de la reposición. |

Las tres últimas se siguen además de la regla general de terminalidad (RF-NEG-05).

Las pruebas de estas cuatro filas llaman a `DevolverAsync` o `AprobarAsync`, capturan la
`ExcepcionDominio` y vuelven a leer el préstamo desde un contexto nuevo para comprobar que el
estado persistido no cambió.

---

## 5. Operaciones y endpoints (RF-NEG-02, RF-NEG-06)

Todas las rutas viven en `Biblioteca.Api/Controllers/PrestamosController.cs`, exigen sesión y
llevan `[RequiereOperacion(...)]`.

| Operación | Endpoint | Cuerpo | Rol | Resultado |
|---|---|---|---|---|
| Solicitar | `POST /prestamos/solicitar` | `{"ejemplarId":"..."}` | Estándar, Administrador | `201` con el préstamo proyectado en `Solicitado` |
| Aprobar | `POST /prestamos/aprobar` | `{"id":"..."}` | Administrador | `200` con `Activo` |
| Rechazar | `POST /prestamos/rechazar` | `{"id":"...","motivo":"..."}` | Administrador | `200` con `Rechazado` |
| Devolver | `POST /prestamos/devolver` | `{"id":"..."}` | Estándar dueño | `200` con `Devuelto`; `403` si no es el dueño |
| Declarar perdido | `POST /prestamos/declarar-perdido` | `{"id":"...","motivo":"..."}` | Administrador | `200` con `Perdido` y multa; `422` si falta la tasa |
| Solicitar especial | `POST /prestamos/solicitar-especial` | `{"ejemplarId":"..."}` | Estándar, Administrador con permiso | `201` con `Solicitado`; `422` si falta `prestamos.especial` |

La respuesta es un `record` plano (`RespuestaPrestamo`), no la entidad `Prestamo`. Esto evita
el ciclo `Socio ↔ Prestamos` de Entity Framework y evita devolver el grafo interno del ORM
(RD-08). Por eso las operaciones exitosas responden `201`/`200` y no un `500` de serialización.

---

## 6. Diagrama

```
                    ┌──────────────┐
      (solicita) ──▶│  Solicitado  │
                    └──────┬───────┘
                           │
              ┌────────────┴────────────┐
              │                         │
       (aprueba)                (rechaza con motivo)
              │                         │
              ▼                         ▼
       ┌─────────────┐          ┌─────────────┐
       │    Activo   │          │  Rechazado  │  ✖
       └──────┬──────┘          └─────────────┘  terminal
              │
    ┌─────────┴──────────┐
    │                    │
(devuelve el dueño)  (se extravía)
    │                    │
    ▼                    ▼
┌───────────┐      ┌───────────┐
│ Devuelto  │      │  Perdido  │  ✖
│  ✖        │      │  ✖        │  terminal
└───────────┘      └───────────┘
terminal
```

`✖` = estado terminal: de aquí no sale ninguna transición.

---

## 7. Dónde vive esto en el código

| Elemento | Archivo |
|---|---|
| Estados canónicos | `src/Biblioteca.Biblioteca/Prestamos/EstadosPrestamo.cs` |
| Enum | `src/Biblioteca.Biblioteca/Prestamos/EstadoPrestamo.cs` |
| Transiciones permitidas y prohibidas | `src/Biblioteca.Biblioteca/Prestamos/TransicionesPrestamo.cs` |
| Operaciones y condiciones | `src/Biblioteca.Biblioteca/Prestamos/ServicioDePrestamos.cs` |
| Entidad `Prestamo` | `src/Biblioteca.Biblioteca/Prestamos/Prestamo.cs` |
| Endpoints | `src/Biblioteca.Api/Controllers/PrestamosController.cs` |
| Restricción `CHECK` y disponibilidad | `src/Biblioteca.Biblioteca/Persistencia/BibliotecaDbContext.cs` |
| Pruebas de la máquina | `tests/Biblioteca.Biblioteca.Tests/MaquinaDeEstadosPrestamosTests.cs` |
| Prueba de integración con Permisos | `tests/Biblioteca.Biblioteca.Tests/IntegracionPrestamosPermisosTests.cs` |

---

## 8. Independencia respecto a la máquina del Core (RF-NEG-09)

Esta máquina **no** es la de Gestión de permisos. Son dos máquinas distintas, en dos
proyectos distintos, y sus pruebas se mantienen separadas:

- Cambiar los estados de permisos (pieza 2) **no obliga** a tocar estos.
- Cambiar estas transiciones **no obliga** a tocar la de permisos.
- El único enlace es el permiso `prestamos.especial`, consultado por la interfaz
  `IServicioDePermisos`; el negocio no conoce los estados de una solicitud de permiso.

---

## 9. Cómo se verifica

Cada proyecto se ejecuta en una invocación distinta; `dotnet test` no acepta dos rutas de
proyecto a la vez (MSB1008):

```powershell
dotnet test tests/Biblioteca.Biblioteca.Tests
```

Las pruebas de la máquina están divididas en tres fases visibles (`Preparar`, `Actuar`,
`Verificar`) y comprueban, entre otras cosas:

- que hay entre 3 y 5 estados y que están declarados en un solo lugar;
- que hay exactamente 3 estados terminales y que de ninguno sale ninguna transición;
- que toda transición permitida sale de un estado no terminal;
- que ninguna transición aparece a la vez como permitida y como prohibida;
- que las cuatro transiciones prohibidas se rechazan **ejecutando la operación real** y
  releyendo el estado persistido;
- que aprobar dos veces no cambia el estado de `Activo`;
- que aprobar respeta socio activo, cupo y préstamos vencidos, y que un ejemplar retirado o
  retenido por otro préstamo vivo se rechaza;
- que devolver un préstamo ajeno se rechaza con `prestamo.noEsDueno` y no cambia el estado;
- que la multa del préstamo perdido se congela con la tasa del proveedor falso;
- que la integración con Gestión de Permisos crea y aprueba una solicitud real antes de
  permitir `SolicitarEspecial`.
