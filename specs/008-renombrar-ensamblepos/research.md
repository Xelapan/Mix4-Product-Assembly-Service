# Research: Renombrar a EnsamblePOS, quitar «Legado» y limpiar comentarios

## Inventario (2026-10-28)

Alcance: código del servicio y pruebas; quedan fuera `bin/`, `obj/` y las migraciones ya generadas.

| Término | Medida | Conteo |
|---|---|---|
| «Legado» | archivos con el término en el nombre | 34 |
| «Legado» | identificadores distintos | 35 |
| «Documento» / «documento» | archivos con el término en el nombre | 39 |
| «Documento» / «documento» | identificadores distintos | 146 |
| Rutas `"/documentos…"` | en `Features/` | 11 |
| Comentarios | líneas | ≈ 1 000 |
| Comentarios con referencias prohibidas | FR-, SC-, T0nn, R#, «feature 00», «constitución», «principio», «§», «Gemini» | 22 |

La limpieza previa con otra herramienta fue parcial: siguen ≈ 1 000 líneas de comentario.

## R1 · Herramienta de renombrado

- **Decision** (aprobada por el usuario: renombrar por palabras completas): no hay IDE en la sesión de implementación (CLI). Cada identificador se renombra con reemplazo de
  **palabra completa y sensible a mayúsculas**, sobre una lista cerrada (`data-model.md`), un identificador o grupo a
  la vez:
  - los archivos se mueven con su nombre nuevo;
  - después de cada paso, `dotnet build` (el compilador detecta cualquier referencia rota o ambigua) y pruebas.

  Prohibido el reemplazo de subcadenas («Documento» → «EnsamblePos» en todo el texto). Las cadenas de texto (rutas,
  mensajes y nombres de tabla o columna) se cambian a mano, una por una.
- **Rationale**: la entrada pedía el renombrado del IDE para no reemplazar texto a ciegas. Con una lista cerrada, el
  límite de palabra y la compilación en cada paso se obtiene la misma seguridad. El compilador sustituye al IDE como
  red.
- **Alternatives considered**: un script con Roslyn (`Microsoft.CodeAnalysis`). Exige una dependencia nueva, y la
  constitución no la permite.

## R2 · Base de datos intacta

- **Decision**:
  - Los nombres de tabla y columna siguen explícitos (`ToTable`, `HasColumnName`). `IdDocumento` ya está mapeado así
    en `EnsambleCafeteriaConfiguration` y `RenglonConfiguration`.
  - Después de renombrar las propiedades se genera una migración de verificación. Si EF propone renombrar llaves,
    índices o FKs (sus nombres por defecto derivan de la propiedad), se fijan los nombres actuales con
    `HasConstraintName`/`HasDatabaseName` hasta que la migración salga **vacía**, y luego se borra sin aplicar.
  - Las migraciones ya generadas no se editan. Sus `Designer.cs` nombran los tipos CLR con cadenas, que no compilan
    contra los tipos, así que siguen válidos.
  - El snapshot sí debe reflejar los tipos nuevos. Por eso la migración de verificación **se conserva** con el nombre
    `EnsambleCaf_RenombradoEnsamblePos`, siempre que su `Up` y su `Down` estén **vacíos**: así actualiza el snapshot
    sin tocar la base. Si no sale vacía, se ajustan los nombres hasta que lo esté.
- **Rationale**: FR-007 y SC-005. Sin el snapshot actualizado, la próxima migración arrastraría el renombrado.

## R3 · Rutas y JSON

- **Decision** (Clarifications): el grupo `/api/ensambles` se mantiene y `/documentos` pasa a `/pos`. El cambio se
  hace de golpe, sin rutas duales. Los catálogos (`/catalogos/...`) no cambian. Los nombres JSON se derivan de las
  propiedades en camelCase, así que renombrar `IdDocumento` produce `idEnsamblePos`.
- **Otros campos con «documento»** (FR-001):
  - vista previa: `enDocumento` → `enEnsamblePos`, `montoDocumento` → `montoEnsamblePos`;
  - filtros del listado: el filtro por número → `idEnsamblePos`.

  Ver `contracts/api.md`.

## R4 · Nombres de slices y carpetas de Features

- **Decision** (aprobada por el usuario el 2026-10-28):
  - la carpeta `Features/EnsambleCafeteria/` y su namespace **no cambian**;
  - slices:
    - `CrearEnsambleCaf` → `CrearEnsamblePos`;
    - `AplicarDocumento` → `AplicarEnsamblePos`;
    - `EliminarDocumento` → `EliminarEnsamblePos`;
    - `ListarDocumentos` → `ListarEnsamblesPos`;
    - `ObtenerDetalle` y `ObtenerMateriasPrimasDescargadas` mantienen su nombre.

  Los DTOs y filas con «Documento» siguen la misma regla: `DetalleDocumentoDto` → `DetalleEnsamblePosDto`,
  `DocumentoListadoDto` → `EnsamblePosListadoDto`, etc. La lista completa está en `data-model.md`.
- **Rationale**: la spec pide que no quede «documento» en el código. El usuario aprobó renombrar slices, DTOs,
  campos de la vista previa y datos de prueba, y conservar la carpeta `EnsambleCafeteria`.

## R5 · Mensajes

- **Decision** (Clarifications): los mensajes visibles usan redacción genérica, sin «documento» ni «POS». Por ejemplo:
  - «El documento ya fue aplicado.» → «El ensamble ya fue aplicado.»;
  - «El documento {id} no fue encontrado.» → «El ensamble {id} no fue encontrado.».

  Las pruebas que comparan el texto se actualizan al texto nuevo; los códigos de estado no cambian.

## R6 · Comentarios

- **Decision**: en cada archivo tocado por el renombrado se aplica el estándar `documentacion-comentarios`. Al final hay
  una pasada sobre los archivos no tocados y un grep de verificación (SC-004).
- **Se conserva el porqué de**:
  - la sandía en línea normal y de gasto;
  - la tolerancia de cuadre;
  - los tokens de concurrencia `Estado`/`Debaja`;
  - el orden de bloqueos `UPDLOCK`;
  - la conversión de unidades del SP;
  - el usuario sin bodegas asignadas que ve todas;
  - `FromSql` para SPs;
  - el mapeo en memoria por objetos de valor.
- **Rationale**: FR-009 y FR-010.

## R7 · Coordinación con el front

- **Decision**: antes de cambiar el servicio, se envía a `ensamble-front` el contrato nuevo (`contracts/api.md`). El
  servicio cambia de golpe, y el front cambia sus rutas y campos en la misma ventana. El servicio local se reinicia con
  el código nuevo al terminar.

## R8 · Constitución

- **Decision**: la 3.6.1 ya usa los nombres nuevos y tiene una nota de transición en IX. Al cerrar la 008 se quita la
  nota (enmienda PATCH 3.6.2).
