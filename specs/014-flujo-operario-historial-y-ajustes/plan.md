# Implementation Plan: Flujo directo de operario, historial sin revisión y ajustes de catálogo/cálculo

**Branch**: `main` | **Date**: 2026-12-07 | **Spec**: [spec.md](./spec.md)
**Status**: Implementado, verificado y desplegado en producción (sincronización retrospectiva en SpecKit).

## Summary

Se consolidó el flujo definitivo de Ensamble POS en `mix4-product-assembly-service` tras retirar la revisión/observaciones de la feature `013`:
- Aplicación directa (`POST /aplicar`) y completado por faltantes (`POST /completar`) con código de colaborador obligatorio.
- Impresión de ticket restringida a ensambles `Completado` o `Aplicado` con `IdResponsable` asignado.
- Eliminación de slices y worker de revisión/auto-aplicación; historial de solo lectura (`Aplicado` y `Completado`) restringido a `INV_ensamblePos.validar` y a la intersección `Gen_BusquedaBodegas @TipoBusqueda = 4` ∩ `DestinoPermitido()`.
- Tolerancia proporcional a la cantidad del ítem en `Cuadre.Verificar`.
- Soporte para platillos categoría `19` con fórmula autorizada (`IdEstado == 4`) sin registros en `Pos_Opcion`.

## Constitution Check

Verificación completa contra `.specify/memory/constitution.md` (v4.0.0) y `docs/Ensamble_de_Combos_POS.md`:

| Principio | Estado | Notas |
| --- | --- | --- |
| I. Vertical Slice | ✅ | Slices dedicados `AplicarEnsamblePos`, `CompletarEnsamblePos`; slices obsoletos de revisión eliminados como unidad. |
| II. DDD Agregado Único | ✅ | Invariantes en `EnsamblePos`, `ConfiguracionPlatillo` y `Cuadre.Verificar`. |
| III. Dominio Libre de Infra | ✅ | `Domain` sin dependencias externas; `Resultados.cs` y `ConfiguracionPlatillo.cs` puros. |
| IV. CQRS MediatR | ✅ | Comandos `AplicarEnsamblePosCommand`, `CompletarEnsamblePosCommand`; consultas sin instanciar agregado. |
| V. AutoMapper Solo Lectura | ✅ | Solo en consultas (`ListarEnsamblesPos`, `ListarHistorialRevision`, `ObtenerDetalle`, catálogos) con `AssertConfigurationIsValid`. |
| VI. Forma vs. Reglas de Negocio | ✅ | FluentValidation valida forma (`AplicarEnsamblePosValidator`, `CompletarEnsamblePosValidator`, `ListarHistorialRevisionValidator`); la exigencia de `codigoEmpleado` sobre borrador al aplicar se valida como regla de negocio (`422`) en el handler. |
| VII. Pipeline Behaviors Ordenados | ✅ | `Logging → Validation → Transaction` intacto; `Transaction` solo en `ICommand<T>`. |
| VIII. Tablas Propias / Modelos MIX3 | ✅ | Migración aditiva `20261125181914_EnsambleCaf_FlujoOperarioAplica`; modelos MIX3 excluidos de migraciones y leídos con `AsNoTracking`. |
| IX. Tablas MIX3 Aisladas | ✅ | `ObtenerDestinosAsignadosAsync` y `ConfiguracionOpciones` usan LINQ + `AsNoTracking` y los SPs aprobados (`Gen_BusquedaBodegas`, `Pos_BusquedaOpcion`). |
| X. Regla de 5 Decimales | ✅ | `Cuadre.Verificar` respeta `Redondeo.A5` (`new Monto(...)`) y ajusta la tolerancia al error matemático `0.000005 × Cantidad`. |
| XI. Seguridad en Servidor | ✅ | Constitución actualizada a v4.0.0; `ObtenerDestinosAsignadosAsync` intersecta `Gen_BusquedaBodegas` tipo 4 con `DestinoPermitido()`; rol `INV_ensamblePos.validar` validado *case-insensitive*. |
| XII. Reloj de Guatemala | ✅ | Todas las fechas de aplicación/completado provienen de `IRelojGuatemala`. |
| XIII. Transacción y Bloqueo | ✅ | `AplicadorEnsamble` mantiene transacción única y lectura de existencias con `UPDLOCK, HOLDLOCK`. |
| XIV. Test-First / Números del Doc | ✅ | `Domain.Tests` (260) y `Features.Tests` (Testcontainers) actualizados con los números de `docs/Ensamble_de_Combos_POS.md`. |
| XV. Análisis de Solo Lectura | ✅ | `/speckit-analyze` ejecutado en modo solo lectura previo a la remediación autorizada. |
| Consistencia `docs/Ensamble_de_Combos_POS.md` | ✅ | Secciones `03.07`, `02.01`, `4 bis` y `6 · Seguridad` actualizadas al comportamiento en producción. |

## Decisiones de compatibilidad

- **Rutas y claves internas heredadas**: se mantienen `GET /api/ensambles/pos/revision/historial`, `GET /api/ensambles/pos/revision/historial/{id}`, la clave de configuración `EnsamblePos:RolRevision` y las columnas de revisión en `Pro_EnsambleCaf` para evitar migraciones destructivas y cambios de configuración en despliegues ya activos.
- **Casing del rol**: Mix4 Core emite `INV_ensamblePos.validar`. Configuración (`appsettings*.json`) y constante `RolRevisionPorDefecto` usan `INV_ensamblePos.validar`, mientras el servidor compara *case-insensitive*.

## Estructura de cambios (`mix4-product-assembly-service`, rama `main`)

- **Dominio**: `Domain/EnsamblePos/EnsamblePos.cs`, `EstadoEnsamblePos.cs`, `EstadoRevision.cs`, `TipoMotivoRevision.cs`, `ConfiguracionPlatillo.cs`, `Domain/Calculo/Resultados.cs`.
- **Seguridad y persistencia**: `Common/Security/IAutorizacionCafeteria.cs`, `AutorizacionCafeteria.cs`, `Infrastructure/Persistence/ConfiguracionOpciones.cs`, `Infrastructure/Persistence/Migraciones/20261125181914_EnsambleCaf_FlujoOperarioAplica.*`.
- **Features**:
  - Nuevos: `AplicarEnsamblePos/`, `CompletarEnsamblePos/`.
  - Actualizados: `ListarHistorialRevision/`, `ListarEnsamblesPos/`, `ObtenerDetalle/`, `ObtenerTicket/`, `ObtenerPlatosFuertes/`, `ObtenerOpcionesPlatillo/`.
  - Eliminados: `EnviarARevision/`, `ValidarEnsamblePos/`, `RechazarEnsamblePos/`, `ConfirmarLecturaRechazo/`, `GuardarResponsable/`, `AutoAplicarEnsamblesPos/`, `Consultas/ListarPorRevisar/`, `Consultas/DetalleRevision/`.
- **Documentación y SpecKit**: `docs/Ensamble_de_Combos_POS.md`, `.specify/memory/constitution.md`, `specs/014-flujo-operario-historial-y-ajustes/`.

## Trazabilidad de commits

- `mix4-product-assembly-service` (rama `main`): `0544a0b`, `2a52f12`, `5b25b8c`.
