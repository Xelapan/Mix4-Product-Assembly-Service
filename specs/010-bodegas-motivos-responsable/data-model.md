# Modelo de datos: 010

## Tabla propia `Pro_EnsambleCaf` (migración con solo `AddColumn`)

| Columna | Tipo | Nulo | Descripción |
|---|---|---|---|
| `IdResponsable` | int | sí | `IdEntidad` del colaborador (`Gen_Entidad`, tipo 10) que responde por el ensamble. `NULL` en borradores y en los aplicados antes de la 010 |
| `IdMovimientoMotivo` | int | sí | `IdMovInventario` del movimiento del motivo en el destino; `NULL` en borradores y en los aplicados antes de la 010 |

Sin claves foráneas (las tablas de MIX3 no se referencian por FK). Nombre de la migración: `EnsambleCaf_Responsable`.

## Agregado `EnsamblePos`

- `IdResponsable` (`int?`) y `IdMovimientoMotivo` (`int?`), ambas asignadas solo en `Aplicar`.
- `Aplicar(calculo, movimientos, fecha, idResponsable)` con `idResponsable` nullable: sin responsable lanza una regla de negocio; `MovimientosAplicados` gana `IdMovimientoMotivo`.
- Regla: no se aplica sin `Motivo` ni sin responsable.

## Movimiento del motivo (`MovimientoDomain`)

- Fábrica `MovimientoMotivo`: `IdBodega = IdEntidad = destino`, `IdTipoMov` = id del motivo, `Sentido` según el factor del tipo
  de movimiento. Líneas, cantidades, costos, precios y observación = los de la recepción.

## Modelos de lectura (sin migración)

- `TipoMovimiento` (`Inv_TipoMov`): `IdTipoMov`, `Nombre`, `Debaja` + factor (columna a confirmar, research R1).
- `Entidad` (`Gen_Entidad`): sin cambios (`Codigo`, `Nombre`, `IdTipoEntidad`, `Debaja` ya mapeados).

## Configuración (`IConfiguration`, sin caché)

| Clave | Defecto | Uso |
|---|---|---|
| `Origen:TiposEntidad` | `[5, 3, 6, 7]` | tipos de las bodegas de origen |
| `Destinos:TiposEntidad` | `[]` | tipos permitidos como destino |
| `Destinos:Entidades` | `[]` (en `appsettings.example.json`: 179, 188, 14140, 169) | entidades destino permitidas aunque su tipo no lo esté |
| `Motivos:Ids` | `[1116, 16, 1129, 46, 43]` | motivos que se ofrecen y se aceptan |
