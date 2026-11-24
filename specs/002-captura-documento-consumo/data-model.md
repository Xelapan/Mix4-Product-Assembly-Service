# Data Model: Captura del documento de consumo

Las formas C# son referencia. Todo en `Domain/Ensamble/Documento/` salvo donde se indica.

## Agregado `EnsambleCafeteria` (raíz) → `Pro_EnsambleCaf`

| Campo | Tipo | Columna | Reglas |
|---|---|---|---|
| `IdDocumento` | int | `IdDocumento int identity PK` | Asignado por la BD. |
| `IdBodega` | int | `IdBodega int not null` | Inmutable; validada contra las bodegas del usuario (R2). |
| `Destino` | `BodegaDestino?` | `IdDestino int null` | ≠ `IdBodega`; tipo de entidad en la lista configurada (R3). |
| `Fecha` | DateTime | `Fecha datetime not null` | Reloj de Guatemala al crear; inmutable. |
| `IdUsuario` | string(36) | `IdUsuario varchar(36) not null` | `UserMix3Id` del token; inmutable. |
| `Estado` | `EstadoDocumento` | `Estado tinyint not null default 0` | `Borrador = 0`, `Aplicado = 1`. |
| `Motivo` | `Motivo?` | `IdMotivo int null` | `ConsumoPersonal = 43`, `Capacitaciones = 46`. |
| `Observacion` | `Observacion` | `Observaciones varchar(500) null` | Texto del usuario recortado, ≤ 500, sin el motivo. |
| `IdEgreso`, `IdIngreso`, `IdEnsamble`, `IdRecepcion`, `IdEntrega`, `FechaAplicado` | int?/DateTime? | columnas homónimas `null` | Solo lectura en esta feature (las llena la aplicación). |
| `Renglones` | `IReadOnlyList<Renglon>` | `Pro_EnsambleCafDetalle` | Sin dos renglones con la misma firma. |

**Métodos** (todos lanzan `ReglaNegocioException` si `Estado == Aplicado`, FR-010):

- `static Crear(int idBodega, string idUsuario, DateTime fecha)` → borrador.
- `CambiarEncabezado(Motivo? motivo, string? observaciones, BodegaDestino? destino)` → destino ≠ origen.
- `AgregarRenglon(int idPlatillo, Cantidad cantidad, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config)`
  → valida (`ValidarOpciones`), calcula firma; si existe un renglón con la firma, suma cantidad (FR-008).
- `EditarRenglon(int idRenglon, Cantidad cantidad, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config)`
  → mismas validaciones; si la nueva firma coincide con otro renglón, se fusionan y el editado desaparece.
- `EliminarRenglon(int idRenglon)`.
- `ItemsAEnsamblar()` → `IReadOnlyList<ItemSolicitado>` (001): por renglón, platillo × cantidad y cada
  opción elegida × cantidad (FR-012).
- `ObservacionFinal` → «{Motivo} - {texto}», «{Motivo}», «{texto}» o vacía (FR-004).

**Validación de opciones** (`ConfiguracionPlatillo`):

1. `config.EsPlatoFuerte` (fórmula autorizada y al menos un tipo de opción) o rechazo (FR-006, FR-014).
2. Cada opción: su `IdOpcionTipo` existe en `config` y su `IdArticulo` está en las opciones de ese tipo
   (FR-007).
3. Como máximo una opción por `IdOpcionTipo` (FR-006, FR-007). Lista vacía válida.

## Entidad `Renglon` → `Pro_EnsambleCafDetalle`

| Campo | Columna | Reglas |
|---|---|---|
| `IdRenglon` | `IdRenglon int identity PK` | — |
| (FK) | `IdDocumento int not null` → `Pro_EnsambleCaf` | cascada al eliminar renglón. |
| `IdPlatillo` | `IdPlatillo int not null` | Plato fuerte válido. |
| `Cantidad` | `Cantidad decimal(18,5) not null CHECK (Cantidad > 0)` | `Cantidad` de 001 (5 decimales, AwayFromZero). |
| `Firma` | `Firma varchar(400) not null` | `FirmaRenglon` (R6). |
| `Opciones` | `Pro_EnsambleCafDetalleOpcion` | Colección de `OpcionElegida`. |

## Value objects

| Tipo | Forma | Reglas |
|---|---|---|
| `OpcionElegida` | `record class (string IdOpcionTipo, int IdArticulo)` → `Pro_EnsambleCafDetalleOpcion (IdRenglon, IdOpcionTipo varchar(36), IdArticulo int)`, PK de las 3 | `IdOpcionTipo` normalizado a mayúsculas sin espacios; record class para mapeo nativo como owned entity en EF Core. |
| `FirmaRenglon` | `string Valor` | `"{IdPlatillo}|{articulo},{articulo},…"` con los artículos ordenados por `IdOpcionTipo` (igual al documento §11 L894); ≤ 400. Mismas opciones asignadas a los mismos tipos → misma firma → se fusionan. |
| `Observacion` | `string? Texto` | Recortada; ≤ 500; vacía → null. |
| `Motivo` | enum `{ ConsumoPersonal = 43, Capacitaciones = 46 }` + nombre | Solo esos dos valores. |
| `BodegaDestino` | `int IdEntidad` | > 0. |
| `ConfiguracionPlatillo` | `IdPlatillo`, `bool TieneFormulaAutorizada`, `IReadOnlyDictionary<string, IReadOnlySet<int>> OpcionesPorTipo` | Construida por `IConfiguracionOpciones`. |

## Puerto (`Domain/Puertos/IConfiguracionOpciones.cs`)

```csharp
Task<ConfiguracionPlatillo> ObtenerAsync(int idPlatillo, CancellationToken ct);
```

## Estados

```text
Crear → Borrador ──(feature de aplicación)──> Aplicado (solo lectura)
```

## Lectura (DTOs de `Features/Catalogos`, mapeados con AutoMapper desde filas)

| Consulta | DTO |
|---|---|
| ObtenerBodegasUsuario | `BodegaDto(int IdEntidad, string Nombre, string Codigo)` |
| ObtenerBodegasDestino | `BodegaDto` |
| ObtenerMotivos | `MotivoDto(int IdMotivo, string Nombre)` |
| ObtenerPlatosFuertes | `PlatoFuerteDto(int IdArticulo, string Nombre, decimal Precio)` |
| ObtenerOpcionesPlatillo | `TipoOpcionDto(string IdOpcionTipo, string Nombre, IReadOnlyList<OpcionDto> Opciones)`; `OpcionDto(int IdArticulo, string Nombre)` |
