# Implementation Plan: Renombrar a EnsamblePOS, quitar «Legado» y limpiar comentarios

**Branch**: `008-renombrar-ensamblepos` | **Date**: 2026-10-28 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/008-renombrar-ensamblepos/spec.md`

## Summary

Renombrado sin cambio de comportamiento, en pasos pequeños que compilan y pasan las pruebas en cada uno:

1. «Legado» → carpeta y tipos en `Infrastructure/Persistence`;
2. dominio (`Domain.Calculo`, `MovimientoDomain`, `DetalleMovimientoDomain`, `EnsamblePos`, `EstadoEnsamblePos`,
   `IdEnsamblePos`);
3. seguridad;
4. Features (slices y DTOs; la carpeta `Features/EnsambleCafeteria` se conserva);
5. rutas `/api/ensambles/pos` y JSON `idEnsamblePos`;
6. mensajes genéricos;
7. comentarios según `documentacion-comentarios`.

La base no cambia: la migración de verificación debe salir vacía. Antes de cambiar el servicio, el front recibe el
contrato nuevo y el cambio se hace de golpe.

## Technical Context

**Language/Version**: C# 14 / .NET 10

**Primary Dependencies**: las existentes. Sin paquetes nuevos: se renombra con lista cerrada y el compilador hace de
red (R1).

**Storage**: sin cambios de esquema (R2).

**Testing**: suite completa en cada paso. Se actualizan solo los nombres y los textos de mensajes en las pruebas,
nunca las cifras ni los códigos de estado.

**Constraints**:
- Sin cambio de comportamiento.
- Migraciones generadas intactas: solo se ajustan referencias de namespace si el compilador lo exige.
- Sin reemplazo de subcadenas.

**Scale/Scope**: 34 archivos y 35 identificadores con «Legado»; 39 archivos y 146 identificadores con «Documento»;
11 rutas; unas 1 000 líneas de comentario, 22 de ellas con referencias prohibidas.

## Constitution Check (3.6.1)

| Principio | Estado | Cómo se cumple |
|---|---|---|
| I. Vertical slice | ✅ | Los slices conservan su estructura y solo cambian de nombre y carpeta. |
| II–III. Dominio | ✅ | El dominio sigue sin referencias a infraestructura; `Domain.Calculo` y `Domain.EnsamblePos`. |
| IV–VII | ✅ | Pipeline, CQRS, AutoMapper y validadores sin cambios de lógica; `AssertConfigurationIsValid` en verde. |
| VIII. EF Core | ✅ | Mapeos explícitos de tabla y columna; migración de verificación vacía (R2). |
| IX. Tablas compartidas | ✅ | La carpeta pasa a `Infrastructure/Persistence`, como ya nombra la 3.6.1. Al cerrar se quita la nota de transición (3.6.2). |
| X–XIII | ✅ | Sin cambios de cálculo, seguridad ni existencias. |
| XIV. Test-first | ✅ | Es un refactor: las pruebas existentes son la red y deben seguir en verde con las mismas cifras en cada paso. No hay comportamiento nuevo que exija pruebas nuevas, salvo las búsquedas de cierre como verificación. |
| Gate de calidad | ✅ | Las reglas de arquitectura que buscan rutas o namespaces (p. ej. `Infrastructure/Legado`) se actualizan a los nombres nuevos en el mismo paso. |

**Resultado**: pasa. Post-diseño: pasa.

## Project Structure

```text
specs/008-renombrar-ensamblepos/
├── plan.md · research.md · data-model.md · quickstart.md
├── contracts/api.md
└── checklists/requirements.md

Infrastructure/Legado/**            → Infrastructure/Persistence/** (Modelos/, Configuraciones/, raíz)
Domain/Ensamble/**                  → Domain/Calculo/**  (y Domain/Ensamble/Documento/** → Domain/EnsamblePos/**)
Domain/Model/Movimiento.cs · DetalleMovimiento.cs → MovimientoDomain.cs · DetalleMovimientoDomain.cs
Common/Security/*                   # CargarEnsamblePosAsync / ValidarEnsamblePosAsync
Features/EnsambleCafeteria/**       # misma carpeta; slices y DTOs renombrados
tests/**                            # mismos movimientos y nombres
specs/002…007/contracts/api.md      # rutas y campos nuevos
```

**Structure Decision**: el mapa completo de nombres está en [data-model.md](./data-model.md). Las carpetas de dominio
siguen a sus namespaces.

## Complexity Tracking

| Desviación | Por qué | Alternativa descartada |
|---|---|---|
| Renombrado por lista cerrada y compilación en lugar del IDE | La implementación corre en CLI sin IDE; Roslyn exigiría una dependencia nueva. | Script con Roslyn. |
| Posible `HasConstraintName`/`HasDatabaseName` explícitos | Fijan los nombres actuales de llaves y FKs para que la migración salga vacía. | Aceptar una migración que renombra constraints. |
| Se conserva una migración vacía `EnsambleCaf_RenombradoEnsamblePos` | Actualiza el snapshot con los tipos nuevos sin tocar la base. | Borrarla y dejar el snapshot con los nombres viejos. |
