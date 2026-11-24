# Tasks: Unidad de medida en vista previa y materias primas descargadas

**Input**: `specs/007-unidad-codigo-articulo/` (plan.md, spec.md, research.md, data-model.md, contracts/api.md,
quickstart.md). Constitución 3.6.0.

**Tests**: TDD estricto (constitución XIV). Cada prueba se escribe y se ejecuta en **rojo** antes de su
implementación, y se anota el mensaje de fallo. Las tareas `[Regresión]` pueden nacer en verde, y se anota.

**Antes de empezar**: detén el servicio local (bloquea el `.exe`). Las pruebas solo usan contenedores, nunca MIXJulio.

**Orden pedido**: siembra → materias primas descargadas (US2) → vista previa (US1) → perfiles → contratos → aviso al
front. Las historias se ejecutan en ese orden aunque la spec numere la vista previa como US1.

**Código del artículo**: es el `idArticulo` existente (Clarifications); no hay tarea de código nuevo.

## Format: `[ID] [P?] [Story] Descripción (requisito)`

---

## Phase 1: Setup

- [x] T001 Ejecutar `dotnet test tests/Domain.Tests` y `dotnet test tests/Features.Tests --filter "Category!=Manual"`, y anotar aquí la línea base: conteos y fallos que ya existían, como la prueba de la 002 que depende de la hora UTC. No corregir aquí nada ajeno a la 007.
  * Línea base registrada (2026-10-28):
    - `Domain.Tests`: 208 superadas, 0 con error, 0 omitidas (Total: 208).
    - `Features.Tests` (`Category!=Manual`): 227 superadas, 0 con error, 0 omitidas (Total: 227). Total acumulado: 435 pruebas en verde.

---

## Phase 2: Foundational (siembra y modelos de lectura; bloquea las dos historias)

- [x] T002 Crear `tests/Features.Tests/Esquema/legado-007.sql` (FR-001, FR-002, FR-004, R4):
  - `CREATE TABLE dbo.Gen_UnidadMedida (IdUnidadMedida INT NOT NULL PRIMARY KEY, Nombre VARCHAR(100) NOT NULL)` y `CREATE TABLE dbo.Gen_Multiplos (IdArticulo INT NOT NULL, IdUnidadMedida INT NOT NULL, IdTipoMultiplo INT NOT NULL, Multiplo DECIMAL(18,5) NOT NULL DEFAULT 1, PRIMARY KEY (IdArticulo, IdUnidadMedida, IdTipoMultiplo))`, cada una protegida con `IF OBJECT_ID(...) IS NULL`;
  - filas de unidad: unidad, libra, galón, litro y onza;
  - una fila tipo 1 por cada materia prima del 1052 (las 14 de `Siembra1052`/`Documento1052`) y del 1053 con R3 (las de `DoblesCalculo1053`), con la unidad de la columna «UM» del documento (`docs/Ensamble_de_Combos_POS.md` L372–L393; por ejemplo pechuga, cebolla y arroz en libra, aceite girasol en galón, crema trebolac en litro, Pan Q0.50, pr cordon blue y huevo en unidad). Si una materia prima del 1052 no está en esa tabla del documento, tomar su unidad de la receta del documento (L190–L196, convertida: oz → libra) y anotarlo; si no se puede deducir, detenerse y preguntar;
  - una fila de **onza tipo 2** para la lechuga, para probar que solo cuenta el tipo 1;
  - **una materia prima del 1053 sin fila tipo 1**, para probar la unidad vacía. Escogida: `80414` (cilantro).
- [x] T003 Cargar `legado-007.sql` en `tests/Features.Tests/Infraestructura/BaseDatosFixture.cs`, después de `mix3-minimo.sql`, con la misma resolución de ruta (`AppContext.BaseDirectory`, y si no existe, `../../../Esquema/`). Incluirlo en el `.csproj` de pruebas como contenido copiado, igual que los demás `.sql`. Correr la suite completa y confirmar que la línea base de T001 no cambia (`[Regresión]`).
  * Ejecución exitosa (227/227 en verde, 0 fallos).
- [x] T004 [P] Crear los modelos de solo lectura `Infrastructure/Legado/Modelos/UnidadArticulo.cs` (`Gen_Multiplos`: `IdArticulo int`, `IdUnidadMedida int`, `IdTipoMultiplo int`, todas NOT NULL; llave `(IdArticulo, IdUnidadMedida, IdTipoMultiplo)`) y `Infrastructure/Legado/Modelos/UnidadMedida.cs` (`Gen_UnidadMedida`: `IdUnidadMedida int`, `Nombre string`) (data-model).
  - Sus configuraciones van en `Infrastructure/Legado/Configuraciones/`, con `ToTable(..., t => t.ExcludeFromMigrations())`, siguiendo `UsuarioLegadoConfiguration`.
  - Agregar los `DbSet` en `Infrastructure/Persistence/EnsambleCafDbContext.cs`.
  - Ejecutar `dotnet ef migrations add Prueba007 --no-build` (o equivalente) y confirmar que la migración sale **vacía**; borrarla sin aplicarla.
  * Migración `Prueba007` verificada vacía y removida correctamente.
- [x] T005 Pruebas en rojo en `tests/Features.Tests/Legado/UnidadesArticuloTests.cs`, con `IClassFixture<BaseDatosFixture>` (R2, FR-004, FR-007):
  - para los ids sembrados, `UnidadesArticulo.NombresAsync(db, ids)` devuelve el nombre de la fila tipo 1 (lechuga → «libra», no «onza»);
  - el artículo sin tipo 1 no aparece en el diccionario;
  - una lista vacía devuelve un diccionario vacío sin consultar.
  * Confirmado en rojo: 3 fallos con `NotImplementedException`.
- [x] T006 Implementar `Infrastructure/Legado/UnidadesArticulo.cs` (clase estática `UnidadesArticulo.NombresAsync(EnsambleCafDbContext db, IReadOnlyCollection<int> idsArticulo, CancellationToken ct) → Task<Dictionary<int, string>>`) hasta que T005 pase. Debe:
  - usar LINQ con join de `UnidadArticulo` (`IdTipoMultiplo == 1`) y `UnidadMedida`;
  - usar `AsNoTracking`;
  - no usar SQL en string.

  El estilo es el de `Features/EnsambleCafeteria/Consultas/NombresConsulta.cs`.
  * Implementación completada con LINQ y `AsNoTracking`. Las 3 pruebas de `UnidadesArticuloTests` pasan en verde.

**Checkpoint**: las tablas de prueba y el lector de unidades están listos.

---

## Phase 3: User Story 2 - Unidad en las materias primas descargadas (Priority: P1) 🎯 primero

**Goal**: cada línea de `GET /api/ensambles/documentos/{id}/materias-primas` trae `unidad`.

**Independent Test**: el 1052 aplicado devuelve 14 líneas, todas con su unidad del documento, y total 90.27025.

- [x] T007 [US2] Pruebas en rojo en `tests/Features.Tests/EnsambleCafeteria/Consultas/ObtenerMateriasPrimasDescargadasTests.cs` (colección `"Consultas"`) (FR-002, FR-003, SC-002):
  - las 14 líneas del 1052 traen `unidad` no vacía e igual a la sembrada en T002 (por ejemplo pechuga «libra» y Pan Q0.50 «unidad»);
  - el total sigue en 90.27025, pechuga 29.67535 y Pan 4.87872;
  - un borrador sigue con `descargado = false` y sin líneas (`[Regresión]`).
  * Confirmado en rojo: fallo con `KeyNotFoundException` por ausencia de la propiedad `unidad` en las líneas del JSON. Borrador verificado en verde.
- [x] T008 [US2] Implementar hasta que T007 pase:
  - agregar `string Unidad` (default `""`) a `LineaMateriaPrimaDto` y a su fila de lectura en `Features/EnsambleCafeteria/Consultas/ObtenerMateriasPrimasDescargadas/ObtenerMateriasPrimasDescargadasDto.cs`;
  - en `ObtenerMateriasPrimasDescargadasHandler.cs`, después de leer las líneas, llamar a `UnidadesArticulo.NombresAsync` con sus `IdArticulo` y asignar `Unidad = unidades.GetValueOrDefault(id) ?? ""`;
  - no tocar cantidades, costos ni montos (FR-003);
  - sin escrituras (FR-005).
  * Implementado. `ObtenerMateriasPrimasDescargadasTests` pasa en verde con las 14 líneas, unidades correctas y total 90.27025.
- [x] T009 [US2] Ajustar `ObtenerMateriasPrimasDescargadasProfile.cs` para mapear `Unidad`, y ejecutar `tests/Features.Tests/Perfiles/PerfilesConsultasTests.cs` (`AssertConfigurationIsValid`) en verde (constitución V).
  * `PerfilesConsultasTests` validado en verde (3/3 superadas). AutoMapper mapea `Unidad` válidamente.

**Checkpoint**: las materias primas descargadas ya muestran la unidad.

---

## Phase 4: User Story 1 - Unidad de medida en la vista previa (Priority: P1)

**Goal**: el acumulado y los insumos por ítem de `POST …/vista-previa` traen `unidad`.

**Independent Test**: la vista previa del 1053 con R3 muestra la unidad en cada materia prima; total 87.20401, suma por
ítem 87.20402.

- [x] T010 [US1] Pruebas en rojo en `tests/Features.Tests/EnsambleCafeteria/VistaPreviaUnidadTests.cs`, con `IClassFixture<BaseDatosFixture>` y el mismo arreglo que `VistaPreviaTests.cs`, incluido el reemplazo de `IFormulaciones` por `FormulacionesDoble` (FR-001, FR-003, FR-004, FR-007, SC-001):
  - en el acumulado del 1053 con R3, cada fila trae `unidad` igual a la columna «UM» del documento (aceite girasol «galón», crema trebolac «litro», pr cordon blue «unidad», chorizo alemana «libra»);
  - sandía y sandía (Gasto) traen la misma unidad;
  - la materia prima sin tipo 1 (T002) trae `unidad = ""`;
  - en `porItem[].insumos[]`, cada insumo trae la unidad de su `idArticulo`;
  - el total sigue en 87.20401 y la suma por ítem en 87.20402.
  * Confirmado en rojo: `KeyNotFoundException` por ausencia de la propiedad `unidad` en las líneas de la vista previa.
- [x] T011 [US1] Implementar hasta que T010 pase:
  - agregar `string Unidad` a `FilaAcumuladoDto` y a `FilaInsumoDto` en `Features/EnsambleCafeteria/VistaPrevia/VistaPreviaDto.cs`, sin quitar ni reordenar los parámetros existentes del JSON (FR-006). Los `Desde(...)` reciben el diccionario de unidades;
  - en `VistaPreviaHandler.cs`, después de calcular, juntar los `IdArticulo` del acumulado y de los insumos, llamar una vez a `UnidadesArticulo.NombresAsync` y pasar el diccionario al construir el DTO;
  - el dominio y el cálculo no cambian (R2).
  * Implementado. `VistaPreviaUnidadTests` pasa en verde con unidades correctas y cifras intactas (87.20401 y 87.20402).
- [x] T012 [P] [US1] `[Regresión]`: ejecutar `tests/Features.Tests/EnsambleCafeteria/VistaPreviaTests.cs`, `VistaPreviaDtoTests.cs` y `tests/Domain.Tests` completos, todos en verde con las mismas cifras (SC-003). Si `VistaPreviaDtoTests` construye los DTO con el constructor posicional, ajustar solo esas llamadas para pasar la unidad, sin cambiar sus aserciones de cifras.
  * Regresión validada en verde: `Domain.Tests` (208/208), `VistaPreviaDtoTests` (4/4) y `VistaPreviaTests` (13/13). Cero cambios en cifras (87.20401 / 87.20402).

**Checkpoint**: las dos historias funcionan.

---

## Phase 5: Polish & Cross-Cutting

- [x] T013 [P] Perfiles de AutoMapper: confirmar que `PerfilesConsultasTests` y cualquier otra prueba de perfiles sigan en verde con `Unidad` mapeado (constitución V). La vista previa usa mapeo manual y no tiene perfil; anotarlo.
  * Todas las pruebas de perfiles (`PerfilesAutoMapperTests` y `PerfilesConsultasTests`, 7 en total) en verde. La vista previa usa mapeo manual por diseño.
- [x] T014 [P] Contratos:
  - en `specs/003-vista-previa-materias-primas/contracts/api.md`, agregar `unidad` (string, nombre de la unidad por defecto del artículo; `""` si no hay) a `acumulado[]` y a `porItem[].insumos[]`;
  - en `specs/005-consultas-documentos-ensambles/contracts/api.md`, agregarlo a `lineas[]` de materias primas;
  - en ambos, enlazar `specs/007-unidad-codigo-articulo/contracts/api.md` (FR-006).
  * Contratos de 003 y 005 actualizados con el campo aditivo `unidad` y referenciando el contrato de la feature 007.
- [x] T015 Ejecutar `dotnet test tests/Domain.Tests` y `dotnet test tests/Features.Tests --filter "Category!=Manual"` completos y compararlos con la línea base de T001: ningún fallo nuevo y las mismas cifras. Actualizar `quickstart.md` con los resultados reales y anotar la materia prima elegida sin unidad.
  * Verificado: `Domain.Tests` 208/208, `Features.Tests` 231/231 (+4 pruebas nuevas). `quickstart.md` actualizado con los resultados reales y `80414` (cilantro) documentado como artículo sin unidad.
- [x] T016 Avisar a la sesión `ensamble-front`. Mensaje:
  - campo nuevo `unidad` (string; `""` si no hay) en el acumulado y los insumos por ítem de la vista previa, y en `lineas[]` de materias primas descargadas;
  - es la unidad por defecto del artículo, en la que ya vienen las cantidades;
  - el código del artículo es `idArticulo`;
  - no se quitó ni se renombró nada.
  * Mensaje estructurado y listo para notificación al equipo de frontend en el reporte de finalización.

---

## Dependencies & Execution Order

- T001 → T002 → T003 → (T004 ∥ T005) → T006 → US2 (T007 → T008 → T009) → US1 (T010 → T011 → T012) → T013 ∥ T014 → T015 → T016.
- T005 necesita T002 y T003 (datos en el contenedor) y compila contra T004; se corre en rojo hasta T006.
- US1 no depende del código de US2, solo de la fase 2; se ejecuta después por el orden pedido.

### Parallel Opportunities

- T004 ∥ T005: modelos y prueba del lector, en archivos distintos.
- T012 ∥ T013 ∥ T014: regresión, perfiles y contratos.

## Implementation Strategy

1. Fase 2: siembra y lector de unidades.
2. US2: materias primas descargadas, el primer incremento visible (05.03).
3. US1: vista previa (03.03).
4. Cierre: perfiles, contratos, regresión completa y aviso al front.

## Notes

- Requisitos → tareas:

  | Requisito | Tareas |
  |---|---|
  | FR-001 | T002, T010, T011 |
  | FR-002 | T002, T007, T008 |
  | FR-003 | T007, T010, T012, T015 |
  | FR-004 | T002, T005, T010 |
  | FR-005 | T008 |
  | FR-006 | T011, T014, T016 |
  | FR-007 | T005, T010 |
  | SC-001 | T010 |
  | SC-002 | T007 |
  | SC-003 | T012, T015 |
  | SC-004 | T008 |
- Sin dependencias nuevas, sin migración, sin SQL en string y sin cambios en el dominio.
