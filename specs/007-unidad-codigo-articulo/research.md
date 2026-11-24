# Research: Unidad de medida en vista previa y materias primas descargadas

Esquema verificado en MIXJulio (2026-10-28, solo lectura: `INFORMATION_SCHEMA` y `OBJECT_DEFINITION`).

## R1 · Qué unidad es «la del artículo»

- **Decision**: la unidad por defecto del artículo es
  `Gen_Multiplos (IdTipoMultiplo = 1).IdUnidadMedida → Gen_UnidadMedida.Nombre`.
- **Rationale**:
  - `Pro_ObtenerFormulacion` la calcula con ese mismo join (`left join Gen_Multiplos m on h.IdArticulo = m.IdArticulo
    and m.IdTipoMultiplo = 1` y `left join Gen_UnidadMedida um on m.IdUnidadMedida = um.IdUnidadMedida`) y la devuelve
    como `UnidadMedidaDefault`.
  - La cantidad `CantidadMP` ya viene convertida a esa unidad (`* mf.Multiplo`).
  - En MIXJulio hay 21 998 filas de tipo 1 y ningún artículo con más de una, así que la unidad es única por artículo.
  - `Gen_Articulo` no tiene columna de unidad.
- **Alternatives considered**:
  - La unidad de la línea de fórmula (`Pro_FormulacionDetalle.IdUnidadMedida`, `UnidadMedidaFormula` del SP): no
    corresponde a la cantidad mostrada (0.05 oz → 0.003125 lb). Descartada por el usuario en el plan.

## R2 · Cómo se obtiene en cada vista

- **Decision**: una sola consulta de lectura por respuesta, con LINQ y `AsNoTracking`, sobre dos modelos nuevos de solo
  lectura en `Infrastructure/Legado`:
  - `UnidadArticulo`, que mapea `Gen_Multiplos` (`IdArticulo`, `IdUnidadMedida`, `IdTipoMultiplo`; sin llave
    propia: llave `(IdArticulo, IdUnidadMedida, IdTipoMultiplo)`);
  - `UnidadMedida`, que mapea `Gen_UnidadMedida` (`IdUnidadMedida`, `Nombre`).

  Ambas tablas van con `ExcludeFromMigrations`. Un lector `UnidadesArticulo.NombresAsync(db, ids)` devuelve
  `Dictionary<int, string>`, igual que `NombresConsulta`. Lo usan:
  - la **vista previa** (003): después de calcular, con los `IdArticulo` del acumulado y de los insumos por ítem;
  - las **materias primas descargadas** (005): con los `IdArticulo` de las líneas del egreso.
- **Rationale**:
  - No cambia el dominio ni el cálculo (FR-003). La unidad es un dato de presentación y no interviene en cantidades,
    costos ni cuadre.
  - Se usa la misma fuente en las dos vistas.
  - `Inv_MovimientoDetalle` no guarda unidad (solo `IdArticulo`, verificado), así que las descargadas necesitan la
    consulta de todos modos.
- **Alternatives considered**:
  - Mapear `UnidadMedidaDefault` del SP en `LineaFormulacionLegado` y llevarlo por `Insumo` → `LineaMateriaPrima` →
    `FilaAcumulado`/`FilaInsumo`. Cambia 6 tipos del dominio de la 001/003 y los dobles de prueba, y además no sirve
    para las descargadas. Descartada.
- **Ítems sin fórmula**: no tienen insumos, así que no se pide unidad. El ítem en sí (fila por ítem) no gana unidad:
  la spec la pide para materias primas e insumos.

## R3 · Constitución

- **Decision**: enmienda **MINOR 3.6.0**, antes de implementar. Agrega a la lista del principio IX
  `Gen_Multiplos` (`IdArticulo`, `IdUnidadMedida`, `IdTipoMultiplo`) y `Gen_UnidadMedida` (`IdUnidadMedida`,
  `Nombre`), ambas de solo lectura.
- **Rationale**: IX enumera los objetos legados permitidos; amplía la lista, como se hizo con `aspnet_Users` en 3.4.0.

## R4 · Pruebas

- **Decision**: esquema de prueba nuevo `tests/Features.Tests/Esquema/legado-007.sql` con `Gen_UnidadMedida` y
  `Gen_Multiplos` mínimas y sus datos (unidad, libra, galón, litro, onza). Asigna la unidad por defecto de cada materia
  prima del 1052 y del 1053 según la columna «UM» del documento (L372–L393): pr cordon blue unidad, chorizo alemana
  libra, aceite girasol galón, crema trebolac litro, etc.
  - Se carga en `BaseDatosFixture`, después de `mix3-minimo.sql`, para que lo vean todas las colecciones (vista previa,
    aplicar y consultas). Es una línea en un archivo de infraestructura de prueba de la 002.
  - Un artículo se deja sin fila tipo 1 para probar la unidad vacía (FR-004).
- **Rationale**: el documento es la fuente de las unidades esperadas. Las cifras no cambian porque las pruebas
  existentes no leen la unidad.

## R5 · Contrato

- **Decision**: se agrega `unidad: string` (nombre; `""` si no hay) en:
  - `VistaPreviaDto.acumulado[]` (`FilaAcumuladoDto`);
  - `VistaPreviaDto.porItem[].insumos[]` (`FilaInsumoDto`);
  - `MateriasPrimasDescargadasDto.lineas[]` (`LineaMateriaPrimaDto`).

  No se quita ni se renombra nada (FR-006). El código del artículo es el `idArticulo` que ya existe (Clarifications).
