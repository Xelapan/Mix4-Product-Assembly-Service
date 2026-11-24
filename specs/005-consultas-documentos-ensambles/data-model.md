# Data Model: Consultas de documentos de consumo

## Cambios

| Objeto | Cambio |
|---|---|
| `Pro_EnsambleCaf.IdUsuarioMix4` | `int NULL`, id de Mix4 del claim `nameidentifier` al crear. |
| `UsuarioLegado` (`aspnet_Users`) | Solo lectura: `UserId` (`Guid`), `UserName` (`string`); `ExcludeFromMigrations`. |

## DTOs

### DocumentoListadoDto

`IdDocumento`, `IdBodega`, `Bodega`, `Fecha`, `IdUsuarioMix3`, `IdUsuarioMix4?`, `Usuario` (nombre de
Mix3, o el id si no se encuentra), `IdMotivo?`, `Motivo?`, `IdDestino?`, `Destino?`, `Renglones`, `Costo?`,
`Estado` («Borrador» | «Aplicado»), `IdEgreso?`, `IdIngreso?`, `IdRecepcion?`, `IdEntrega?`.

`PaginaDto<T>`: `Pagina`, `Tamano`, `Total`, `Elementos`.

### DetalleDocumentoDto

Campos del listado + `Observaciones`, `FechaAplicado?`, `IdEnsamble?`, `Renglones[]` (`IdRenglon`,
`IdPlatillo`, `Platillo`, `Cantidad`, `Opciones[]` con `IdOpcionTipo`, `IdArticulo`, `Articulo`).

### MateriasPrimasDescargadasDto

`IdDocumento`, `IdEgreso?`, `Descargado`, `Lineas[]` (`IdArticulo`, `Articulo`, `Cantidad`, `Costo`,
`Monto`), `Total`.

## Validación de forma

| Filtro | Regla |
|---|---|
| `fechaInicio`, `fechaFin` | requeridas; `fechaInicio ≤ fechaFin` |
| `pagina` | ≥ 1 (defecto 1) |
| `tamano` | 1–100 (defecto 20) |
| ids (`bodegas`, `idDocumento`, `idMotivo`, `idDestino`, `idMovimiento`, `idUsuarioMix4`) | > 0 |
| `idUsuarioMix3` | Guid |
| `renglonesMin/Max`, `costoMin/Max` | ≥ 0 y mínimo ≤ máximo |
| `estado` | Borrador o Aplicado |

## Cifras de referencia (26/10/2026, Cafeteria Esperanza)

| Consulta | Esperado |
|---|---|
| Listado | 1052: usuario, Consumo Personal, GTH, 3 renglones, 90.27024, Aplicado, 23/22/50/51 |
| Detalle | 3 renglones (Pollo ×4, Pollo ×2, Chuleta ×2) con opciones |
| Materias primas | 14 líneas, total 90.27025 |
