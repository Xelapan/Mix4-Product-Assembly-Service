# Data Model: mapa de renombrado (aprobado por el usuario 2026-10-28)

La base de datos no cambia: tablas, columnas, llaves, índices y FKs conservan sus nombres (R2).

## Reglas generales (para todo lo que no esté en las tablas)

1. **Palabra completa y sensible a mayúsculas.** Nunca se reemplaza una subcadena suelta. Cada cambio es un
   identificador completo de esta lista o de la columna «Nuevo».
2. Identificadores con **`Documento`** (PascalCase) → `EnsamblePos`. Ejemplos:
   - `DocumentoListadoDto` → `EnsamblePosListadoDto`;
   - `FechaDocumento` → `FechaEnsamblePos`;
   - `Documento1052` → `EnsamblePos1052`;
   - `CrearDocumentoAsync` → `CrearEnsamblePosAsync`.

   **Plural** `Documentos` → `EnsamblesPos`. Ejemplos: `ListarDocumentos` → `ListarEnsamblesPos`;
   `consultasDeDocumentos` → `consultasDeEnsamblesPos`.
3. Identificadores con **`documento`** (camelCase o variables) → `ensamblePos`. Ejemplos: `documento` →
   `ensamblePos`, `itemsDocumento` → `itemsEnsamblePos`, `documento1052` → `ensamblePos1052`.
4. **Nombres de prueba** con guiones bajos (`Aplicar_un_documento_ya_aplicado…`): `documento` → `ensamble`,
   `documentos` → `ensambles`, `Documento` → `Ensamble` (p. ej. `Aplicar_un_ensamble_ya_aplicado…`,
   `Documento1052_en_Esperanza…` → `Ensamble1052_en_Esperanza…`).
5. Identificadores con **`Legado`** → se quita `Legado` (ver tabla). Si al quitarlo queda vacío o choca, se usa la
   columna «Nuevo».
6. **No se tocan**:
   - textos de tabla y columna en `ToTable`/`HasColumnName` (`"IdDocumento"`, `"Pro_EnsambleCaf"`…);
   - el contenido de las migraciones ya generadas;
   - los archivos `.sql`;
   - `docs/`;
   - el texto «documento de referencia».

## Dominio

| Hoy | Nuevo |
|---|---|
| carpeta y namespace `Domain/Ensamble` (`…Domain.Ensamble`, `.Aplicacion`, `.VistaPrevia`) | `Domain/Calculo` (`…Domain.Calculo`, `.Aplicacion`, `.VistaPrevia`) |
| carpeta y namespace `Domain/Ensamble/Documento` | `Domain/EnsamblePos` (`…Domain.EnsamblePos`) |
| `EnsambleCafeteria`, `DocumentoEnsamble` | `EnsamblePos` |
| `EstadoDocumento` | `EstadoEnsamblePos` |
| `IdDocumento` (agregado, `Renglon`, DTOs, queries y commands) | `IdEnsamblePos` (columna `IdDocumento`) |
| `Domain/Model/Movimiento.cs` → `Movimiento` | `MovimientoDomain` |
| `Domain/Model/DetalleMovimiento.cs` → `DetalleMovimiento` | `DetalleMovimientoDomain` |
| `IdEnsamble` | sin cambio |

## Seguridad (`Common/Security`)

| Hoy | Nuevo |
|---|---|
| `CargarDocumentoAsync` / `ValidarDocumentoAsync` | `CargarEnsamblePosAsync` / `ValidarEnsamblePosAsync` |
| `AutorizacionCafeteria`, `IAutorizacionCafeteria` | sin cambio |

## Persistencia

| Hoy | Nuevo |
|---|---|
| carpeta `Infrastructure/Legado/` (namespace `…Infrastructure.Legado`, `.Modelos`, `.Configuraciones`) | `Infrastructure/Persistence/` (`…Infrastructure.Persistence`, `.Modelos`, `.Configuraciones`); los archivos de `Legado/Configuraciones` van a la carpeta `Persistence/Configuraciones` existente |
| `AddLegado()`, `LegadoServiceCollectionExtensions` | `AddPersistencia()`, `PersistenciaServiceCollectionExtensions` |
| `MovimientoLegado`, `MovimientoDetalleLegado`, `EnsambleLegado` | `Movimiento`, `MovimientoDetalle`, `Ensamble` |
| `ArticuloLegado`, `EntidadLegado`, `UsuarioLegado` | `Articulo`, `Entidad`, `Usuario` |
| `ExistenciaLegado`, `FormulacionLegado`, `LineaFormulacionLegado` | `Existencia`, `Formulacion`, `LineaFormulacion` |
| `TipoMovLegado`, `OpcionPosLegado`, `BitacoraNegativaLegado` | `TipoMovimiento`, `OpcionPos`, `BitacoraExistenciaNegativa` |
| `*LegadoConfiguration` | `*Configuration` (p. ej. `MovimientoConfiguration`); `BitacoraNegativaLegadoConfiguration` → `BitacoraExistenciaNegativaConfiguration` |
| `ExistenciasLegado`, `MovimientosInventarioLegado`, `FormulacionesLegado` | `Existencias`, `MovimientosInventario`, `Formulaciones` |
| `CatalogoArticulosLegado`, `ConfiguracionOpcionesLegado`, `TiposOpcionLegado` | `CatalogoArticulos`, `ConfiguracionOpciones`, `TiposOpcion` |
| `UnidadArticulo`, `UnidadMedida`, `UnidadesArticulo`, `BodegaUsuarioFila`, `OpcionFila`, `TipoOpcionFila`, `ExistenciasConBloqueo` | se mueven, sin cambio de nombre |
| `EnsambleCafeteriaConfiguration` | `EnsamblePosConfiguration` |
| DbSet `Documentos` | `EnsamblesPos` |
| DbSet `EnsamblesLegado` | `Ensambles` |
| `EnsambleCafDbContext` y los demás DbSet | sin cambio |
| sección de configuración `"Legado": { "CompatibilityLevel" }` (appsettings y código que la lee) | `"Persistencia": { "CompatibilityLevel" }` |

**Homónimos permitidos (vigilar al compilar)**:
- Hay clases y DbSet con el mismo nombre (`Existencias`, `MovimientosInventario`, `TiposOpcion`) en contextos
  distintos. Si el compilador marca una ambigüedad, se califica con el namespace en ese archivo, sin renombrar.
- `Usuario`, `Entidad` y `Articulo`: si chocan con otro tipo, se califica, sin renombrar.

## Features (la carpeta `Features/EnsambleCafeteria/` y su namespace **no cambian**)

| Hoy | Nuevo |
|---|---|
| `CrearEnsambleCaf*` (carpeta y tipos) | `CrearEnsamblePos*` |
| `AplicarDocumento*` | `AplicarEnsamblePos*` |
| `EliminarDocumento*` | `EliminarEnsamblePos*` |
| `Consultas/ListarDocumentos*` | `Consultas/ListarEnsamblesPos*` |
| `DocumentoListadoDto`, `DocumentoListadoFila` | `EnsamblePosListadoDto`, `EnsamblePosListadoFila` |
| `DetalleDocumentoDto`, `DetalleDocumentoFila` | `DetalleEnsamblePosDto`, `DetalleEnsamblePosFila` |
| `AplicarDocumentoDto` | `AplicarEnsamblePosDto` |
| vista previa: `MontoDocumento`, `EnDocumento` | `MontoEnsamblePos`, `EnEnsamblePos` (JSON `montoEnsamblePos`, `enEnsamblePos`) |
| rutas `"/documentos…"` | `"/pos…"` (contrato) |
| mensajes con «documento» | redacción genérica con «ensamble» (R5) |
| `ObtenerDetalle*`, `ObtenerMateriasPrimasDescargadas*`, `Catalogos/*`, `AgregarRenglon`, `EditarRenglon`, `EliminarRenglon`, `CambiarEncabezado`, `VistaPrevia` | sin cambio de nombre (solo sus identificadores internos con «Documento») |

## Pruebas

| Hoy | Nuevo |
|---|---|
| `Documento1052`, `Documento1053` (datos) y `Documento1052Tests`, `Documento1053Tests` | `EnsamblePos1052`, `EnsamblePos1053`, `EnsamblePos1052Tests`, `EnsamblePos1053Tests` |
| `*DocumentoTests` (`AplicarDocumentoTests`, `EliminarDocumento*Tests`, `ListarDocumentos*Tests`, `DocumentoEliminadoInvisibleTests`…) | `*EnsamblePosTests` (`AplicarEnsamblePosTests`, `EliminarEnsamblePos*Tests`, `ListarEnsamblesPos*Tests`, `EnsamblePosEliminadoInvisibleTests`…) |
| `LegadoManualTests` | `BaseMix3ManualTests` |
| variable de entorno `MIX_LEGADO_CONNECTION` | `MIX_LECTURA_CONNECTION` (solo pruebas manuales de lectura) |
| rutas en pruebas `"/api/ensambles/documentos…"` | `"/api/ensambles/pos…"` |
| reglas de arquitectura que buscan `Infrastructure/Legado`, `Domain.Ensamble` o `"documentos"` | se actualizan a los nombres nuevos |
| métodos de prueba con `documento` | regla 4 |
