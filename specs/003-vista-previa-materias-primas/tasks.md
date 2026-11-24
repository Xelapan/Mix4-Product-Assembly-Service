# Tasks: Vista previa de materias primas durante la captura

**Input**: `specs/003-vista-previa-materias-primas/` — plan.md, spec.md, research.md, data-model.md,
contracts/api.md, quickstart.md

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md` §«Vista previa». Las cifras del 1053 son del
documento; los ids ≥ 80000 son sintéticos donde el documento no da id.

**TDD estricto (constitución XIV)**: cada test se escribe, se ejecuta y **debe fallar** antes de su
implementación (miembros nuevos con `NotImplementedException` para que compile en rojo).

**Restricciones**:
- `CalculadoraEnsamble` solo se toca en T008, exigido por el test de existencias (T001) y referenciado al
  requisito FR-009 de la feature 001.
- Sin AutoMapper: el usuario decidió mapeo manual (plan, principio V). La tarea «DTOs y perfil» del pedido
  queda como DTOs con mapeo manual y test de mapeo.
- Cambios en código de la 002 (Gemini) aprobados por el usuario; los tests existentes de la 002 deben
  seguir en verde.

## Format: `[ID] [P?] [Story] Description (requisito)`

---

## Phase 1: Test del caso 1053 en rojo (dominio)

- [X] T001 [US1] Escribir `tests/Domain.Tests/Ensamble/ConstructorVistaPreviaTests.cs` (rojo) con el fixture `tests/Domain.Tests/Datos/Documento1053.cs` existente: ítems de R1 (Tipico × 3 y sus opciones) y R2 (Los altos × 2 y sus opciones) como **documento**; ítems de R3 (Cordon Bleu, Arroz, Macedonia, Limonada cardamomo, Pan sin mantequilla × 2) como **renglón**. Calcular `documento = CalculadoraEnsamble.Calcular(59, entrada con ítems R1+R2)` y `total = CalculadoraEnsamble.Calcular(59, entrada con R1+R2+R3)`, luego `ConstructorVistaPrevia.Construir(documento, total, idsR3)`. Afirmar: `MontoDocumento 56.39063`, `MontoRenglon 30.81338`, `MontoTotal 87.20401`, `NumeroLineas 23`; Pan Q0.50 `EnDocumento 3.00000`, `EsteRenglon 5.00000`, `Total 8.00000`; `sandia` y `sandia (Gasto)` como dos filas de 0.01657, `Existencia 22.90452` solo en la normal y `null` en la de gasto; frijol colorado `Estado Faltante`, `Falta 3.62525`; el resto `Ok`; `SumaPorItem 87.20402`; Cafe Termo una vez, `Cantidad 5.00000`, `CostoUnitario 1.68123`; Huevos revueltos y Pan sin mantequilla con `SoloIngreso` y 0 insumos; exactamente los 5 ítems de R3 con `EsDelRenglon`; Frijol parado con `TieneFaltante`; `EsAplicable false`. Orden de `Acumulado` por monto descendente (FR-003, FR-004, FR-005, FR-007, FR-010, SC-001, SC-002)
- [X] T002 [US1] Crear los tipos de `data-model.md` en `Domain/Ensamble/VistaPrevia/` con `ConstructorVistaPrevia.Construir` que lanza `NotImplementedException`: `EstadoFila` (`Ok`, `Faltante`), `FilaAcumulado` («EsteRenglon = A5(Total − EnDocumento); Existencia null en la línea de gasto; Falta solo si Faltante»), `FilaInsumo`, `FilaItem` («SoloIngreso = SinFormula»), `VistaPrevia`. Ejecutar T001: **rojo** por `NotImplementedException` y por la falta de `ResultadoCalculo.Existencias`

---

## Phase 2: Conversión renglón → ítems y reglas del dominio (reutilización, 002)

- [X] T003 [P] [US1] Escribir `tests/Domain.Tests/EnsambleCafeteria/ItemsDeTests.cs` (rojo): `Renglon.ItemsDe(15709, new Cantidad(4), [(G1,6469),(BEBIDA,18182),(PAN16,6545)])` → 4 `ItemSolicitado` (15709, 6469, 18182, 6545) con cantidad 4.00000; sin opciones → solo el platillo; Arroz en G1 y G2 → dos ítems 6540. Agregar `public static IReadOnlyList<ItemSolicitado> ItemsDe(int idPlatillo, Cantidad cantidad, IEnumerable<OpcionElegida> opciones) => throw new NotImplementedException();` en `Domain/Ensamble/Documento/Renglon.cs` (FR-001)
- [X] T004 [P] [US1] Escribir `tests/Domain.Tests/EnsambleCafeteria/ReglasRenglonTests.cs` (rojo) con las configuraciones de `tests/Domain.Tests/EnsambleCafeteria/Datos/Configuraciones.cs`: dos opciones en un tipo → `ReglaNegocioException` «No se permite más de una opción por tipo de opción.»; opción no configurada → excepción; `EsPlatoFuerte == false` → excepción; lista vacía válida. Crear `Domain/Ensamble/Documento/ReglasRenglon.cs` con `public static void Validar(int idPlatillo, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config) => throw new NotImplementedException();` (FR-008)
- [X] T005 [US1] Implementar `Renglon.ItemsDe` (platillo × cantidad y cada opción × cantidad) y mover el cuerpo de `EnsambleCafeteria.ValidarOpciones` a `ReglasRenglon.Validar` **sin cambiar mensajes**; en `Domain/Ensamble/Documento/EnsambleCafeteria.cs` reemplazar el cuerpo de `ItemsAEnsamblar()` por `_renglones.SelectMany(r => Renglon.ItemsDe(r.IdPlatillo, r.Cantidad, r.Opciones))` y las llamadas a `ValidarOpciones` por `ReglasRenglon.Validar`, eliminando el método privado. T003 y T004 en **verde** y **todos** los tests existentes de `tests/Domain.Tests/EnsambleCafeteria/` y `tests/Features.Tests/EnsambleCafeteria/` siguen en verde (FR-001, FR-008)

---

## Phase 3: Cálculo para la vista previa y constructor (dominio)

- [X] T006 [US1] Escribir `tests/Domain.Tests/Ensamble/ServicioVistaPreviaTests.cs` (rojo) con NSubstitute sobre `IFormulaciones`, `ICatalogoArticulos`, `IExistencias` alimentados por `Documento1053`: `CalcularVistaPreviaAsync(59, itemsR1R2, itemsR3)` devuelve `(Documento, Total)` con `Documento.TotalMateriasPrimas == 56.39063m` y `Total.TotalMateriasPrimas == 87.20401m`; `IFormulaciones.ObtenerAsync` se llama una sola vez por cada par (artículo, cantidad) distinto; `ICatalogoArticulos.ObtenerAsync` e `IExistencias.ObtenerAsync` una vez cada uno; con `itemsDocumento` vacío, `Documento` tiene 0 ítems y 0 líneas y `Total` igual al cálculo de R3 solo; con ambos vacíos devuelve dos resultados vacíos sin lanzar. Agregar el método a `Domain/Ensamble/ServicioCalculoEnsamble.cs` lanzando `NotImplementedException` (FR-001, SC-005)
- [X] T007 [US1] Implementar `CalcularVistaPreviaAsync` en `Domain/Ensamble/ServicioCalculoEnsamble.cs`: agrupar cada conjunto por artículo; formulaciones con caché `Dictionary<(int, decimal), FormulacionArticulo>`; catálogo de la unión una vez; existencias de los ids de materias primas de ambos conjuntos una vez (misma regla `IdsMateriasPrimas`); `CalculadoraEnsamble.Calcular` para documento y para la unión; conjunto vacío → resultado vacío (sin la excepción de `CalcularAsync`, que no cambia). T006 en **verde**
- [X] T008 [US1] (Exigido por T001; feature 001 FR-009) Agregar `IReadOnlyDictionary<int, Cantidad> Existencias` al final de `ResultadoCalculo` en `Domain/Ensamble/Resultados.cs` y llenarlo en `Domain/Ensamble/CalculadoraEnsamble.cs` con `entrada.Existencias`. Sin otro cambio en la calculadora. Todos los tests de la 001 siguen en verde
- [X] T009 [US1] Implementar `ConstructorVistaPrevia.Construir` en `Domain/Ensamble/VistaPrevia/ConstructorVistaPrevia.cs` según research R5 (Acumulado por `ClaveMateriaPrima` del total; `EnDocumento` del resultado documento o 0; delta y totales con `Cantidad`/`Monto`; existencia de `total.Existencias`, ausente = 0, null en la línea de gasto; estado por `total.Faltantes`; orden monto desc, artículo, gasto. Por ítem desde `total.Items` con `EsDelRenglon`, `SoloIngreso`, `TieneFaltante`; `SumaPorItem = Σ SumaInsumos`; `EsAplicable` y `Motivos` de `total`). T001 en **verde** (FR-003–FR-007, FR-010)

---

## Phase 4: Handler de la vista previa (slice)

- [X] T010 [US1] Crear `tests/Features.Tests/Infraestructura/DoblesCalculo1053.cs` con implementaciones en memoria de `IFormulaciones`, `ICatalogoArticulos`, `IExistencias` (datos de la tabla «Por ítem» y la vista «Acumulado» del documento, por id de artículo) e `IConfiguracionOpciones` (configuraciones de Tipico 6528, Los altos 17672 y Cordon Bleu 6508 con los ids reales de `MIXJulio`: Jamon de pavo 20093, Frijol volteado 6537, Frijol parado 6538, Champurrada 17925, Cafe 6570, Chorizo 15405, Platano frito 16164, Huevos revueltos 6514, Macedonia 6541, Arroz 6540, Limonada 18182, Pan sin mantequilla 27738; materias primas con ids ≥ 80000 y comentario R14), y `ApiFactoryVistaPrevia.cs` que hereda de `ApiFactory` y reemplaza esos 4 servicios en `ConfigureTestServices` (research R8)
- [X] T011 [US1] Escribir `tests/Features.Tests/EnsambleCafeteria/VistaPreviaTests.cs` (rojo): sembrar por SQL en el contenedor el documento 1053 en bodega 59 con R1 y R2 guardados (`Pro_EnsambleCaf`, `Pro_EnsambleCafDetalle`, `Pro_EnsambleCafDetalleOpcion`) y, con el token del usuario A, `POST /api/ensambles/documentos/{id}/vista-previa` con R3 Cordon Bleu × 2 en captura → 200 con `montoDocumento 56.39063`, `montoRenglon 30.81338`, `montoTotal 87.20401`, `numeroLineas 23`, `sumaPorItem 87.20402`, un faltante de frijol colorado 3.62525; sin renglón en captura → `montoRenglon 0.00000` y totales del documento (FR-001, FR-003, FR-004, SC-001)
- [X] T012 [US1] Agregar a `VistaPreviaTests.cs` (rojo) el caso de edición: guardar también R3, enviar R3 como renglón con `idRenglonEditado` = id de R3 → `montoDocumento 56.39063` (sin R3), `montoRenglon 30.81338`, `montoTotal 87.20401`; `idRenglonEditado` inexistente → 422 (FR-011)
- [X] T013 [US1] Crear el slice `Features/EnsambleCafeteria/VistaPrevia/`: `VistaPreviaQuery.cs` (`IQuery<VistaPreviaDto>`: `IdDocumento`, `RenglonEnCapturaDto? Renglon`, `int? IdRenglonEditado`), `VistaPreviaEndpoint.cs` (`POST documentos/{id}/vista-previa` dentro del grupo con autorización), `VistaPreviaHandler.cs`: (1) `ValidarDocumentoAsync` (T019; mientras tanto, temporalmente sin validación de bodega); (2) renglones guardados por proyección `AsNoTracking` sin `IdRenglonEditado`; (3) `Renglon.ItemsDe` por renglón; (4) si hay renglón: `IConfiguracionOpciones.ObtenerAsync`, `ReglasRenglon.Validar`, `Renglon.ItemsDe`; (5) `CalcularVistaPreviaAsync`; (6) `ConstructorVistaPrevia.Construir`; (7) `VistaPreviaDto.Desde`. Sin `SaveChanges`, sin instanciar `EnsambleCafeteria`. T011 y T012 en **verde**

---

## Phase 5: DTOs y mapeo (manual)

- [X] T014 [P] [US2] Escribir `tests/Features.Tests/EnsambleCafeteria/VistaPreviaDtoTests.cs` (rojo): construir un `ResultadoVistaPrevia` pequeño a mano y verificar que `VistaPreviaDto.Desde` copia todos los campos de `contracts/api.md` (`acumulado`, `porItem` con `insumos`, `montoDocumento`, `montoRenglon`, `montoTotal`, `sumaPorItem`, `numeroLineas`, `faltantes`, `esAplicable`, `motivos`), con `estado` como `"ok"`/`"faltante"` y cantidades/montos como `decimal` de 5 decimales (FR-005, FR-006)
- [X] T015 [US2] Implementar `Features/EnsambleCafeteria/VistaPrevia/VistaPreviaDto.cs` (records `VistaPreviaDto`, `FilaAcumuladoDto`, `FilaItemDto`, `FilaInsumoDto`, `FaltanteDto` y `static VistaPreviaDto Desde(ResultadoVistaPrevia)` con constructores; sin AutoMapper). T014 verde; T011 sigue verde
- [X] T016 [P] [US3] Agregar a `VistaPreviaTests.cs` la verificación del filtro del lado de la pantalla: la respuesta del 1053 incluye **todas** las filas (23 en `acumulado`, 15 en `porItem`) con `estado` y `tieneFaltante`, y filtrar en el test por `estado == "faltante"` deja solo frijol colorado, y por `tieneFaltante` solo Frijol parado, sin cambiar los totales (FR-006)

---

## Phase 6: Validador

- [X] T017 [P] [US4] Escribir `tests/Features.Tests/Validadores/VistaPreviaValidatorTests.cs` con `TestValidate` (rojo): «IdDocumento > 0»; «IdRenglonEditado > 0 si viene»; «si viene IdRenglonEditado, Renglon es obligatorio»; renglón: «IdPlatillo > 0; Cantidad > 0; Opciones no null»; cada opción con `OpcionEntradaValidator` de `Features/EnsambleCafeteria/Comun`. Crear `VistaPreviaValidator.cs` vacío (FR-008)
- [X] T018 [US4] Implementar `Features/EnsambleCafeteria/VistaPrevia/VistaPreviaValidator.cs`; T017 verde; agregar a `VistaPreviaTests.cs` que cantidad 0 → 400 y dos opciones en el mismo tipo → 422 (regla de dominio vía `ReglasRenglon`) (FR-008)

---

## Phase 7: Autorización

- [X] T019 [US4] Escribir en `tests/Features.Tests/Seguridad/AutorizacionCafeteriaTests.cs` (rojo): `ValidarDocumentoAsync` con usuario A sobre un documento de 59 → `(59, Borrador)`; sobre uno de 269 → `NoEncontradoException`; inexistente → `NoEncontradoException`; y que no instancia el agregado (el `ChangeTracker` queda sin entradas de `EnsambleCafeteria`). Agregar la firma `Task<(int IdBodega, EstadoDocumento Estado)> ValidarDocumentoAsync(int idDocumento, CancellationToken ct = default)` a `Common/Security/IAutorizacionCafeteria.cs` y a `AutorizacionCafeteria.cs` lanzando `NotImplementedException` (FR-009)
- [X] T020 [US4] Implementar `ValidarDocumentoAsync` con proyección `AsNoTracking` de `IdBodega` y `Estado` + `ObtenerBodegasPermitidasAsync`; T019 verde
- [X] T021 [US4] Usar `ValidarDocumentoAsync` en `VistaPreviaHandler` (aplicado → `ReglaNegocioException` «La vista previa solo está disponible para documentos en borrador.») y agregar a `VistaPreviaTests.cs`: sin token → 401; usuario B sobre el documento de 59 → 404; documento aplicado (`Estado = 1` por SQL) → 422 (FR-009, SC-004)

---

## Phase 8: Cero escrituras

- [X] T022 [US4] Agregar a `VistaPreviaTests.cs`: antes y después de cada llamada de vista previa (con y sin renglón, con edición) comparar `COUNT(*)` y `CHECKSUM_AGG(BINARY_CHECKSUM(*))` de `Pro_EnsambleCaf`, `Pro_EnsambleCafDetalle` y `Pro_EnsambleCafDetalleOpcion`: iguales (FR-002, SC-003)

---

## Phase 9: Cierre

- [X] T023 Ejecutar `dotnet test --filter "Category!=Manual"` en la solución con Docker en marcha: todo verde (001, 002 y 003)
- [X] T024 [P] Verificar: `Features/EnsambleCafeteria/VistaPrevia/**` sin `SaveChanges`, sin `IMapper` y sin `new EnsambleCafeteria`/`CargarDocumentoAsync`; `CalculadoraEnsamble.cs` solo cambió en T008; no hay `Math.Round` fuera de `Domain/Comun/Redondeo.cs` (constitución IV, V, X)
- [X] T025 Avisar a Gemini (nota en `specs/003-vista-previa-materias-primas/quickstart.md`, sección «Cambios en código de la 002») de los cambios en `Renglon.cs`, `ReglasRenglon.cs`, `EnsambleCafeteria.cs`, `IAutorizacionCafeteria.cs` y `AutorizacionCafeteria.cs`

---

## Dependencies & Execution Order

```text
T001–T002 (1053 en rojo)
  → T003–T005 (ItemsDe y ReglasRenglon)
    → T006–T009 (servicio, Existencias, constructor) → T001 verde
      → T010–T013 (dobles y handler)
        → T014–T016 (DTO y filtro) → T017–T018 (validador)
          → T019–T021 (autorización) → T022 (cero escrituras) → T023–T025
```

Rojo antes de verde: T001/T002→T009, T003/T004→T005, T006→T007, T011/T012→T013, T014→T015,
T017→T018, T019→T020.

## Parallel Examples

```text
T003, T004   (archivos distintos)
T014, T016, T017
T024 con T025
```

## Implementation Strategy

1. **MVP de dominio**: T001–T009 (cifras exactas del 1053 sin base de datos).
2. **Slice**: T010–T013.
3. **Contrato, validación y seguridad**: T014–T021.
4. **Cero escrituras y cierre**: T022–T025.

## Cobertura de requisitos

| Requisito | Tareas |
|---|---|
| FR-001 mismo cálculo, documento + renglón | T003, T005–T007, T011, T013 |
| FR-002 sin escrituras | T013, T022, T024 |
| FR-003 Acumulado | T001, T009, T011 |
| FR-004 totales en montos | T001, T009, T011 |
| FR-005 Por ítem | T001, T009, T014, T015 |
| FR-006 filtro en pantalla con estados | T014, T016 |
| FR-007 faltante normal + gasto | T001, T009 |
| FR-008 validación del renglón | T004, T005, T017, T018 |
| FR-009 sesión y bodega | T019–T021 |
| FR-010 aplicable y motivos | T001, T009 |
| FR-011 edición de renglón | T012, T013 |
| SC-001 / SC-002 cifras del 1053 | T001, T011 |
| SC-003 cero escrituras | T022 |
| SC-004 rechazos | T021 |
| SC-005 < 1 s | T006 (lecturas mínimas); medición manual en quickstart §3 |
