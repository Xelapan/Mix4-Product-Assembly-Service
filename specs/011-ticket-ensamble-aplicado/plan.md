# Implementation Plan: Ticket de un EnsamblePOS aplicado

**Spec**: [spec.md](spec.md) | Sin dependencias nuevas; sin migración, tablas ni SPs nuevos.

## Diseño

- Slice `Features/EnsambleCafeteria/Consultas/ObtenerTicket/`: `Query`, `Validator`, `Handler`, `Endpoint`, `Dto`, `FormateadorTicket`.
- `Handler` pide el detalle con `ObtenerDetalleQuery` vía `IMediator` (misma autorización y lectura), rechaza si el estado no es `Aplicado` con `ReglaNegocioException` (422) y delega el formato a `FormateadorTicket`.
- `FormateadorTicket`: clase estática pura (`DetalleEnsamblePosDto`, ancho y encabezado -> líneas); se prueba sin base de datos. Etiquetas a 8 columnas, cantidad a 6, costo a la derecha, sangría para guarniciones y continuaciones.
- `Ticket:Ancho` (defecto 40, mínimo 16) y `Ticket:Encabezado` (defecto `["MIX 4"]`, blancos ignorados) se leen en el handler en cada solicitud; ambos van en `appsettings.example.json`.
- Detalle (`ObtenerDetalle`): `RenglonDetalleDto.Costo` calculado con las líneas del ingreso; sin estado por renglón.
- Listado (`ListarEnsamblesPos`): `FechaAplicado` en el DTO; `TipoFecha` en `Query` y `Validator` (400 si no es `creacion` o `aplicacion`); con `aplicacion` el `Handler` filtra y ordena por `FechaAplicado` y el resumen parte de la misma consulta filtrada.

## Pruebas (TDD)

Unitarias del formateador (ancho, ajuste de palabras, guarniciones, sin DPI, formato completo a 40 columnas, encabezado configurable) e integración: ticket (200, 404, 422, sin DPI, ancho configurable), costo por renglón del detalle, `fechaAplicado` y `tipoFecha` del listado.
