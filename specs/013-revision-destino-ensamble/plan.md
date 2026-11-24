# Implementation Plan: Revisión del Ensamble POS por el área destino

**Branch**: `013-revision-destino-ensamble` | **Date**: 2026-11-24 | **Spec**: [spec.md](spec.md)
Sin dependencias nuevas. Una migración EF sobre la tabla propia `Pro_EnsambleCaf`; sin cambios en tablas ni SPs de MIX3.

## Technical Context

- .NET 10, EF Core 10.0.14 (LINQ; `AsNoTracking` en lecturas; SQL solo para SPs y `UPDLOCK`), MediatR 14.2.0, FluentValidation 12.2.0, AutoMapper 14.0.0 (solo lectura), `BackgroundService` de .NET.
- Pruebas: xUnit, Shouldly, NSubstitute, Testcontainers.MsSql.
- Reloj de Guatemala (`IRelojGuatemala`), inyectable y reemplazable en pruebas.
- Roles en el JWT de Mix4 Core (claim estándar `role`).
- Bodegas asignadas vía `Gen_BusquedaBodegas`.
- Sin incógnitas abiertas: ver [research.md](research.md).

## Constitution Check (v3.7.1)

| Principio | Estado |
|---|---|
| I Vertical slice | OK. Slices nuevos: `EnviarARevision`, `ValidarEnsamblePos`, `RechazarEnsamblePos`, `Consultas/ListarPorRevisar`, `Consultas/DetalleRevision` y `AutoAplicarEnsamblesPos` (comando + worker). La lógica común de aplicar va a `Features/EnsambleCafeteria/Comun/AplicadorEnsamble`. Se retira el slice `AplicarEnsamblePos`. Sin controllers. |
| II Agregado único | OK. Estados y reglas en `EnsamblePos`: `EnviarARevision`, `Rechazar`, `Aplicar` (exige En revisión), creador ≠ revisor, `AsegurarBorrador` exige Borrador. |
| III Dominio libre | OK. El dominio solo gana estados, métodos y campos. |
| IV CQRS | OK. Enviar, validar, rechazar y auto-aplicar son `ICommand`. «Por revisar» es `IQuery` con LINQ, sin instanciar el agregado. |
| V AutoMapper solo lectura | OK. Solo campos nuevos en DTOs de lectura. |
| VI Forma vs negocio | OK. El validador revisa id > 0 y motivo 1–500. Estados, permisos y creador son negocio. |
| VII Pipelines | OK. Los comandos nuevos pasan por Validation y Transaction; el worker envía comandos por MediatR. |
| VIII EF propias | OK. Migración solo sobre `Pro_EnsambleCaf` (columnas nulables, una con default) e índice `(Estado, FechaProximoIntento)`. |
| IX MIX3 inmutable | OK. Sin cambios de esquema ni SPs. `Gen_BusquedaBodegas` se reutiliza con los tipos de destino. Los 5 movimientos se escriben como hoy. |
| X 5 decimales | OK. El cálculo no cambia; las cifras 90.27024 y 87.20401 se verifican. |
| XI Seguridad servidor | OK. La cafetería opera por la bodega de origen, como hoy. «Por revisar», su detalle, validar y rechazar validan en el servidor el rol `INV_ensamblePos.Validar` y que el destino esté entre las bodegas destino asignadas; solo sobre ensambles En revisión. Lo demás es «no encontrado». La auto-aplicación es un comando interno sin endpoint: usa la excepción de comandos internos del sistema (XI, v3.7.1) y valida las mismas reglas de negocio, bodega y estado. |
| XII Reloj | OK. Envío, revisión, vencimiento y reintento usan el reloj de Guatemala. El usuario sale del token, o de configuración en la auto-aplicación; nunca del cliente. |
| XIII Transacción y bloqueo | OK. Validar y auto-aplicar reutilizan la transacción única con `UPDLOCK, HOLDLOCK`. Un ensamble por transacción en la auto-aplicación. |
| XIV Test-first | OK. Pruebas rojas primero (ver Pruebas). |
| XV Analyze solo lectura | OK. |

## Complexity Tracking

Sin violaciones; no hay desviaciones que justificar.

## Diseño

- **Dominio**
  - `EstadoEnsamblePos.EnRevision = 2`. `AsegurarBorrador()` exige `Borrador`, así que editar, cambiar el responsable o eliminar en revisión da 422.
  - `EnviarARevision(calculo, usuario, fecha)` valida lo de `VerificarAplicable` + responsable + cálculo sin errores ni descuadre (ignora faltantes) y fija `FechaProximoIntento` a la hora límite: `EnsamblePos:AutoAplicacion:HoraLimite` (variable de entorno `EnsamblePos__AutoAplicacion__HoraLimite`, formato 24 h `HH:mm`, por defecto 18:00) del día siguiente al envío.
  - `Rechazar(motivo, revisor, fecha)` exige `EnRevision` y revisor ≠ creador.
  - `Aplicar(..., revisor, automatico)` exige `EnRevision`; si no es automático, revisor ≠ creador.
  - `PosponerAutoAplicacion(fecha)` mueve el próximo intento a la hora límite del día siguiente.
- **Autorización** (`AutorizacionCafeteria`)
  - `ObtenerDestinosAsignadosAsync` (R2) y `ValidarRolRevision()` (403).
  - `CargarEnsamblePosParaRevisionAsync(id)`: rol + destino asignado + En revisión, si no 404. Lo usan solo los endpoints de revisión; el resto no cambia.
- **`AplicadorEnsamble`** (R4): mueve aquí el cuerpo del handler actual de Aplicar y recibe el `Guid` del usuario de los movimientos. Revalida el responsable guardado (ya no se envía código al validar) y conserva la observación de los movimientos.
- **Slices**
  - `EnviarARevision` (`POST /pos/{id}/enviar-revision`): carga con `CargarEnsamblePosAsync` (bodega de origen), calcula sin bloqueo y llama `EnviarARevision`.
  - `ValidarEnsamblePos` (`POST /pos/{id}/validar`): rol + destino; usa el cálculo con bloqueo y el usuario del token.
  - `RechazarEnsamblePos` (`POST /pos/{id}/rechazar`).
  - `Consultas/ListarPorRevisar` (`GET /pos/revision`): LINQ de En revisión con destino ∈ asignados, sin fechas, ordenado por `FechaEnvio`; casi los campos del listado más las horas restantes y si hay faltantes.
  - `Consultas/DetalleRevision` (`GET /pos/revision/{id}`): reutiliza el armado del detalle y el cálculo de la vista previa sobre lo guardado, solo lectura.
  - `AutoAplicarEnsamblesPos`: `AutoAplicarEnsamblePosCommand(id)` + `AutoAplicacionWorker` (R5).
- **Lecturas**: detalle y listado normales (sin cambios de visibilidad) agregan los campos de trazabilidad y el estado `EnRevision`; el filtro `estado` lo admite. El ticket marca «sin aplicar» todo lo que no esté Aplicado. La vista previa de un En revisión ignora el renglón sin guardar.
- **Roles**: pantalla `INV_ensamblePos.vista` (front); revisión `INV_ensamblePos.Validar` (front y servicio).
- **Configuración**: `EnsamblePos:RolRevision` (`INV_ensamblePos.Validar`), `EnsamblePos:UsuarioSistema`, `EnsamblePos:AutoAplicacion:{IntervaloMinutos, Habilitada}` en `appsettings.example.json`, sin secretos.

## Pruebas (TDD)

- **Dominio**: transiciones válidas e inválidas; enviar con faltantes sí y con descuadre o sin responsable no; creador ≠ revisor; `AsegurarBorrador` en revisión; posponer a las 18:00 del día siguiente.
- **Integración (Testcontainers)**: los escenarios de [quickstart.md](quickstart.md).
  - Las pruebas actuales de Aplicar pasan a Validar: mismos números, observación, responsable y concurrencia.
  - Para la auto-aplicación, el worker se apaga con `Habilitada=false` y el comando se prueba con el reloj falso.
  - Se agregan pruebas de concurrencia (validar contra auto-aplicar) y de permisos (sin rol 403, destino ajeno 404, creador 422).
  - Las cifras 90.27024 y 87.20401 no cambian.

## Documentos a actualizar al cerrar

- `docs/Ensamble_de_Combos_POS.md`: flujo con revisión, estados, auto-aplicación y quién queda en los movimientos.
- Nota de reemplazo en los contratos de la 004/012 sobre `POST /aplicar`.
- `appsettings.example.json`.
