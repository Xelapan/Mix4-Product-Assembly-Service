# Tasks: Cálculo de materias primas y costos del documento de consumo

**Input**: `specs/001-calculo-materias-primas/` — plan.md, spec.md, research.md, data-model.md,
contracts/calculadora-ensamble.md, quickstart.md

**Fuente de verdad**: `docs/Ensamble_de_Combos_POS.md`. El código C# del documento y de los anexos es
referencia de reglas, no implementación a copiar.

**TDD estricto (constitución XIV)**: cada test se escribe antes de su implementación, se ejecuta y
**debe fallar** (rojo) antes de implementar. Para que compilen en rojo, la fase 2 crea tipos y una
`CalculadoraEnsamble.Calcular` que lanza `NotImplementedException`.

**Convenciones**: namespaces `mix4_product_assembly_service.Domain.*` y `mix4_product_assembly_service.*`.
Toda cifra `decimal`; todo redondeo con `Redondeo.A5` (ningún `Math.Round` fuera de
`Domain/Comun/Redondeo.cs`). xUnit + Shouldly (+ NSubstitute para puertos). Asserts de cifras con
igualdad exacta (`9.19548m`). Tests con datos sintéticos (Ids ≥ 80000) solo como complemento y con el
comentario `// Complemento sintético: la regla también se prueba con cifras del documento en <Test>.`
(research R14).

**Fuera de alcance (otras features)**: conversión de renglones a ítems, una opción por tipo, rol y
bodega.

## Format: `[ID] [P?] [Story] Description (requisito)`

---

## Phase 1: Setup

- [X] T001 Crear `Domain/Domain.csproj`: `Microsoft.NET.Sdk`, `net10.0`, `Nullable enable`, `ImplicitUsings enable`, `RootNamespace mix4_product_assembly_service.Domain`, sin `PackageReference` ni `ProjectReference` (plan, principio III)
- [X] T002 Editar `mix4-product-assembly-service.csproj`: `<Compile|Content|None Remove="Domain/**;tests/**" />`, `<ProjectReference Include="Domain/Domain.csproj" />`, `Microsoft.EntityFrameworkCore.Design` 10.0.13 → 10.0.14 con `PrivateAssets all` (plan, Stack)
- [X] T003 [P] Crear `tests/Domain.Tests/Domain.Tests.csproj` (`net10.0`, `IsPackable false`): xunit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, Shouldly, NSubstitute en versión estable fijada; solo `<ProjectReference Include="../../Domain/Domain.csproj" />` (research R11)
- [X] T004 [P] Crear `tests/Features.Tests/Features.Tests.csproj` (`net10.0`, `IsPackable false`): xunit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, Shouldly en versión estable fijada; `<ProjectReference Include="../../mix4-product-assembly-service.csproj" />`; sin Testcontainers todavía (research R13)
- [X] T005 Agregar `Domain/Domain.csproj`, `tests/Domain.Tests/Domain.Tests.csproj` y `tests/Features.Tests/Features.Tests.csproj` a `mix4-product-assembly-service.slnx`
- [X] T006 Mover `Domain/Abstracts/APis/IFeatureModule.cs` a `Common/Discovery/IFeatureModule.cs` (namespace `mix4_product_assembly_service.Common.Discovery`, agregar `using Microsoft.AspNetCore.Routing;` si usa `IEndpointRouteBuilder`); actualizar `Common/Discovery/FeatureDiscoveryExtensions.cs` e implementadores; borrar `Domain/Abstracts` (plan, principio III)
- [X] T007 Mover `Common/Exceptions/ReglaNegocioException.cs` a `Domain/Comun/ReglaNegocioException.cs` (namespace `mix4_product_assembly_service.Domain.Comun`); actualizar `using` en `Domain/Model/Movimiento.cs` y `Common/Exceptions/GlobalExceptionHandler.cs` (plan, principio III)
- [X] T008 Eliminar la carpeta `Controllers/` (`WeatherForecastController.cs`) y `WeatherForecast.cs`; quitar `AddControllers()`/`MapControllers()` de `Program.cs` si existen (plan, Constitution Check principio I)
- [X] T009 `dotnet build mix4-product-assembly-service.slnx` sin errores ni advertencias nuevas

**Checkpoint**: 4 proyectos compilan; `Domain` sin paquetes; no existe `Controllers/`.

---

## Phase 2: Foundational — helper de redondeo, tipos y datos

### Redondeo (test → rojo → implementación)

- [X] T010 [P] Escribir `tests/Domain.Tests/Comun/RedondeoTests.cs` (`[Theory]`): `A5(0.004976m) == 0.00498m`, `A5(0.000005m) == 0.00001m`, `A5(-0.000005m) == -0.00001m`, `A5(8.993905m) == 8.99391m`, `A5(55.17289m / 6m) == 9.19548m`, `A5(0.016425m) == 0.01643m`; crear `Domain/Comun/Redondeo.cs` con `A5` que lanza `NotImplementedException`; ejecutar y confirmar **rojo** (FR-006)
- [X] T011 [P] Escribir `tests/Domain.Tests/Comun/CantidadMontoTests.cs`: `new Cantidad(0.004976m).Valor == 0.00498m`; `new Monto(1.2345678m).Valor == 1.23457m`; `Monto.De(new Cantidad(0.43750m), new Monto(26.78551m)).Valor == 11.71866m`; suma redondeada; igualdad por valor; crear `Domain/Comun/Cantidad.cs` y `Domain/Comun/Monto.cs` como `readonly record struct` vacíos (sin redondeo) y confirmar **rojo** (FR-006)
- [X] T012 Implementar `Domain/Comun/Redondeo.cs`: `Math.Round(x, 5, MidpointRounding.AwayFromZero)` — único `Math.Round` del repositorio; T010 en **verde** (FR-006, principio X)
- [X] T013 Implementar `Cantidad` y `Monto` (constructor guarda `Redondeo.A5(valor)`; `Cero`; `+`, `-`, `<`, `>`; `Monto.De(Cantidad, Monto)`); T011 en **verde** (FR-006)
- [X] T014 Reemplazar en `Domain/Model/Movimiento.cs` `Math.Round(cantidad * costo, 5)` y `Math.Round(cantidad * precio, 5)` por `Redondeo.A5(...)` (principio X)

### Tipos de dominio (esqueletos según data-model.md)

- [X] T015 [P] Crear `Domain/Ensamble/ItemSolicitado.cs` (`sealed record (int IdArticulo, Cantidad Cantidad)`; «Cantidad > 0; si no, `ReglaNegocioException`») y `Domain/Ensamble/Insumo.cs` (`sealed record (int IdArticulo, string Nombre, Cantidad Cantidad, Monto Costo, Monto Precio, bool Gasto, bool? ControlExistencias)`; «ControlExistencias NULL = artículo sin tipo») (FR-001, FR-003, FR-016)
- [X] T016 [P] Crear `Domain/Ensamble/FormulacionArticulo.cs` (`sealed record (int FormulasAutorizadas, IReadOnlyList<Insumo> Insumos)`; «Si es > 1, Insumos vacío») y `Domain/Ensamble/ArticuloCatalogo.cs` (`sealed record (int IdArticulo, string Nombre, Monto Costo, Monto Precio)`) (FR-014, FR-015)
- [X] T017 [P] Crear `Domain/Ensamble/EstadoItem.cs` (`enum { ConFormula, SinFormula, ErrorConfiguracion }`), `LineaInsumo.cs`, `ItemEnsamblado.cs`, `ClaveMateriaPrima.cs`, `LineaMateriaPrima.cs`, `Faltante.cs`, `Cuadre.cs` en `Domain/Ensamble/` con los campos exactos de data-model.md («Resultado») (FR-005, FR-007, FR-008, FR-009, FR-010)
- [X] T018 [P] Crear `Domain/Ensamble/EntradaCalculo.cs` (`Items`, `Formulaciones: IReadOnlyDictionary<int, FormulacionArticulo>`, `Catalogo`, `Existencias`; «Existencia ausente = 0») y `Domain/Ensamble/ResultadoCalculo.cs` (`IdBodega`, `Items`, `MateriasPrimas`, `Faltantes`, `Cuadre`, `TotalItems`, `EsAplicable`, `Motivos`) (FR-011)
- [X] T019 Crear `Domain/Ensamble/CalculadoraEnsamble.cs`: `public static ResultadoCalculo Calcular(int idBodega, EntradaCalculo entrada) => throw new NotImplementedException();`

### Datos de prueba (cifras del documento)

- [X] T020 [P] Crear `tests/Domain.Tests/Datos/Documento1052.cs` (docs §1 y §3):
  - **Ítems** (sin agrupar, como los arma la captura): 15709×4, 6469×4, 18182×4, 6545×4, 15709×2, 6469×2, 6608×2, 27738×2, 25523×2, 6540×2, 18817×2, 18182×2, 6545×2, 27739×2
  - **Costos MP** (precio 0.00000): 19690 pechuga pollo bandeja 24.35200 · 460 tocino perry 32.14370 · 25461 chuleta ahumada 26.78551 · 18130 pr esencia limon cardamomo 6.44639 · 14492 pr lechuga escarola 20.53673 · 6374 Pan Q0.50 0.20328 · 451 tomate rojo 6.31582 · 1855 pr aderezo mil islas 5.37422 · 1852 pr relleno champinon 28.51743 · 620 cebolla 10.52694 · 635 aceite girasol 44.46531 · 2106 zanahoria 5.78961 · 412 arroz precocido gallo dorado 4.80389 · 407 pr salsa vino 2.79631
  - **Formulaciones** (`FormulasAutorizadas` 1, insumos para la cantidad total, Gasto=false, ControlExistencias=true salvo indicación; las cantidades se pasan crudas al constructor de `Cantidad`). **Cifras derivadas**: receta por unidad de docs §1 × cantidad × múltiplo (onza→libra 0.06250, onza→galón 0.01244), verificadas contra el consolidado de §3 (research R8); el fixture lleva el comentario `// Derivado de la receta §1 × múltiplo; verificado contra el consolidado §3.`: 15709 (6): 19690 1.21860, 460 0.37500, 14492 0.30000, 1855 0.24000, 451 0.26250, 2106 0.07500, 620 0.06000, 635 0.01866, 6374 12.00000, + agua (Id 80001, 0.50000, costo 0.01000, ControlExistencias=false, comentario de complemento sintético) · 25523 (2): 25461 0.43750, 407 0.31250, 1852 0.06250, 14492 0.10000, 1855 0.08000, 451 0.08750, 2106 0.02500, 620 0.02000, 635 **0.004976**, + 01BATCH (Id 1578, 4.00000, costo 0.00000, ControlExistencias=false — dato real del SP) · 6469 (6): 451 0.26250, 2106 0.07500, 620 0.06000, 14492 0.01875, 1855 **0.016425** · 6540 (2): 412 0.18420 · 18182 (6): 18130 1.64250 · 6545 (6): 6374 12.00000 · 6608, 27738, 18817, 27739: `FormulasAutorizadas` 0, insumos vacíos
  - **Catálogo** (todos los ítems; costo de catálogo 0.00000 en los 10 según docs §1): precios del documento (§1 y §4, detalle del ingreso 22) 15709 Pollo a la Plancha 39.00000 · 25523 Chuleta Cerdo Salsa Champinon. 39.00000 · 6469 Porcion ensalada mixta 13.00000 · 6540 Arroz 5.00000 · 6545 Pan con ajo, 6608 Jugo Papaya, 27738 Pan sin mantequilla, 18817 Ensalada mixta, 27739 Pan con mantequilla 0.00000; **complemento sintético por decisión del usuario**: 18182 Limonada cardamomo 3.00000 (no se usa el 0.00000 del documento). Precios de materias primas (§4, detalle del egreso 23): tocino 19.00000, Pan Q0.50 0.50000, cebolla 3.50000, arroz precocido 5.00000; el resto 0.00000
  - **Existencias Cafeteria Esperanza (59)**: 19690 2.90000 · 460 4.00000 · 25461 1.65625 · 18130 7.51625 · 14492 7.50000 · 6374 50.00000 · 451 4.29080 · 1855 5.73324 · 1852 0.46875 · 620 10.73467 · 635 3.00000 · 2106 3.40788 · 412 27.19937 · 407 11.96875
  - Exponer `Items`, `ItemsAgrupados`, `Formulaciones`, `Catalogo`, `ExistenciasEsperanza`, `Entrada(existencias)` y `const int Esperanza = 59`
- [X] T021 [P] Crear `tests/Domain.Tests/Datos/ParqueCentral.cs`: `const int Id = 269`; existencias = las 13 MP de 1052 en 1000.00000 (complemento sintético, comentario) y 6374 Pan Q0.50 en 0.00000 (dato del documento)
- [X] T022 [P] Crear `tests/Domain.Tests/Datos/Documento1053.cs` copiando de docs §«Vista previa» la tabla «La misma vista previa en "Por ítem"» y la vista «Acumulado»: ítems Tipico (6528) 3, Jamon de pavo 3, Frijol volteado 3, Champurrada 3, Cafe Termo 3 + 2, Los altos (17672) 2, Chorizo 2, Frijol parado 2, Platano frito 2, Huevos revueltos 2 (0 fórmulas), Cordon Bleu (6508) 2, Arroz 2, Macedonia 2, Limonada cardamomo 2, Pan sin mantequilla 2 (0 fórmulas); insumos con cantidad, costo y gasto de cada ítem (incluye `sandia` y `sandia (Gasto)` 0.01657 a 18.94743 en Los altos) más líneas en 0.00000: Pan Q0.50 en Los altos (documento) y ajo y pr sandia decoracion asignadas a Los altos (**asignación sintética**: el documento no dice a qué ítem pertenecen; comentario R14); existencias de «Acumulado» (frijol colorado −3.25025, sandia 22.90452, …); catálogo de los 15 ítems: precios del documento Tipico 42.00000, Los altos 55.00000, Cordon Bleu 55.00000 y costo de catálogo 0.00000 de Huevos revueltos y Pan sin mantequilla; el resto de precios es **complemento sintético** con comentario R14; Ids ≥ 80000 donde el documento no da Id

**Checkpoint**: T010–T011 en verde; proyecto de tests compila.

---

## Phase 3: Tests de los casos dorados en rojo (US1, US2)

- [X] T023 [P] [US1] Escribir `tests/Domain.Tests/Ensamble/Documento1052Tests.cs` sobre `CalculadoraEnsamble.Calcular(59, Documento1052.Entrada(ExistenciasEsperanza))` con ítems agrupados: (a) 10 ítems, 6 `ConFormula`, 4 `SinFormula`; cantidades 15709 6.00000, 25523 2.00000, 6469 6.00000, 6540 2.00000, 18182 6.00000, 6545 6.00000, 6608/27738/18817/27739 2.00000 (FR-001, FR-005); (b) `SumaInsumos`/`CostoUnitario`/`Monto`: 15709 55.17289/9.19548/55.17288 · 25523 17.98781/8.99391/17.98782 · 18182 10.58820/1.76470/10.58820 · 6469 3.19710/0.53285/3.19710 · 6545 2.43936/0.40656/2.43936 · 6540 0.88488/0.44244/0.88488; sin fórmula costo 0.00000 (FR-006, FR-008); (c) `Precio` = catálogo en los 10 con cifras del documento (39.00000, 39.00000, 13.00000, 5.00000 y 0.00000) salvo Limonada 3.00000 (sintético por decisión del usuario), y precio de las materias primas del documento (tocino 19.00000, Pan Q0.50 0.50000, cebolla 3.50000, arroz 5.00000, resto 0.00000) (FR-014); (d) 14 MP, todas `Gasto == false`, cantidad/monto: 19690 1.21860/29.67535 · 460 0.37500/12.05389 · 25461 0.43750/11.71866 · 18130 1.64250/10.58820 · 14492 0.41875/8.59976 · 6374 24.00000/4.87872 · 451 0.61250/3.86844 · 1855 0.33643/1.80805 · 1852 0.06250/1.78234 · 620 0.14000/1.47377 · 635 0.02364/1.05116 · 2106 0.17500/1.01318 · 412 0.18420/0.88488 · 407 0.31250/0.87385; orden por monto desc; total MP 90.27025; `TotalItems` 90.27024 (FR-007); (e) aceite de 25523: `Cantidad == 0.00498m` (documento) y monto 0.22144 (**derivado**: A5(0.00498 × 44.46531); comentario en el test) (FR-006); (f) agua y 01BATCH ausentes de insumos y MP (FR-004). Ejecutar: **rojo**
- [X] T024 [P] [US1] Escribir `tests/Domain.Tests/Ensamble/FiltrosTests.cs` (complemento sintético, Ids ≥ 80000): una línea 0.00000 se omite; un ítem con fórmula cuyas líneas son todas sin control o 0 queda `SinFormula` con costo y precio de catálogo y fuera del cuadre (FR-004, FR-005). Ejecutar: **rojo**
- [X] T025 [P] [US2] Escribir `tests/Domain.Tests/Ensamble/ExistenciasTests.cs`: (a) 1052 en 59 → sin faltantes, `EsAplicable` true; (b) 1052 en 269 → un `Faltante` 6374 Requerido 24.00000, Existencia 0.00000, Falta 24.00000; `EsAplicable` false; `Motivos` contiene `"faltan 24.00000 Pan Q0.50"`; otras 13 sin faltante (FR-009, FR-011); (c) complemento sintético: artículo sin fila de existencia = 0; normal 0.6 + gasto 0.6 con existencia 1.0 → faltante 0.20000 informado una vez y ambas líneas `ConFaltante` (FR-009). Ejecutar: **rojo**
- [X] T026 [P] [US2] Escribir `tests/Domain.Tests/Ensamble/Documento1053Tests.cs`: 13 `ConFormula` + 2 `SinFormula`; Cafe Termo cantidad 5.00000 y costo unitario 1.68123; Cordon Bleu 11.75855; Tipico 6.87978; 23 líneas MP con `sandia` y `sandia (Gasto)` separadas; total MP 87.20401; un faltante frijol colorado Requerido 0.37500, Existencia −3.25025, Falta 3.62525; `EsAplicable` false (FR-001, FR-007, FR-009). Ejecutar: **rojo**

**Checkpoint**: T023–T026 compilan y fallan por `NotImplementedException`.

---

## Phase 4: Calculadora hasta verde (US1 → US2)

- [X] T027 [US1] Implementar en `Domain/Ensamble/CalculadoraEnsamble.cs` ítems y materias primas: por ítem, estado según data-model («FormulasAutorizadas > 1 → ErrorConfiguracion; sino, insumos tras filtros == 0 → SinFormula; sino ConFormula»); filtrar `ControlExistencias` y `Cantidad != 0`; costo formulado A5(A5(Σ montos) ÷ cantidad) o de catálogo; precio siempre de catálogo; `Monto` = A5(cantidad × costo unitario); consolidar MP por `ClaveMateriaPrima` solo de ítems `ConFormula`; orden de MP por monto desc, IdArticulo, Gasto; `TotalItems`. T023 y T024 en **verde** (FR-003–FR-008, FR-014)
- [X] T028 [US2] Extender `CalculadoraEnsamble.Calcular`: agrupar MP por IdArticulo, requerido = Σ cantidades (normal + gasto), existencia = `GetValueOrDefault` (0), `Faltante` si requerido > existencia con Falta = A5(requerido − existencia), marcar `ConFaltante`, `Motivos` «faltan {Falta:0.00000} {Nombre}», `EsAplicable` = sin faltantes. T025 y T026 en **verde** (FR-009, FR-011)

**Checkpoint**: US1 y US2 en verde (MVP de cálculo).

---

## Phase 5: User Story 3 — Verificación de cuadre (P2)

- [X] T029 [US3] Escribir `tests/Domain.Tests/Ensamble/CuadreTests.cs`: (a) 1052 → TotalMateriasPrimas 90.27025, TotalFormulado 90.27024, Diferencia 0.00001, Tolerancia 0.00006, N 6, Cuadra; (b) 1053 → 87.20401 vs 87.20404 (cifra derivada, spec Assumptions), Diferencia 0.00003, Tolerancia 0.00013, Cuadra; (c) complemento sintético: `Cuadre.Verificar(new Monto(10.00000m), ítems ConFormula con montos que suman 10.00010m, N 6)` → Cuadra false, y vía calculadora `EsAplicable` false con motivo «el costo formulado no cuadra con las materias primas»; (d) ítem `SinFormula` con costo de catálogo 5.00000 no cambia TotalFormulado. Ejecutar: **rojo** (FR-010, FR-011)
- [X] T030 [US3] Implementar `Cuadre.Verificar(Monto totalMp, IEnumerable<ItemEnsamblado> items)` en `Domain/Ensamble/Cuadre.cs` («Solo ítems ConFormula. Diferencia = A5(|MP − Formulado|); Tolerancia = 0.00001 × N; Cuadra = Diferencia ≤ Tolerancia») e integrarlo en `CalculadoraEnsamble`: `EsAplicable = sin faltantes && Cuadra`, motivo de cuadre al final. T029 en **verde** (FR-010, FR-011)

---

## Phase 6: Artículo con más de una fórmula autorizada (FR-015)

- [X] T031 [US2] Escribir `tests/Domain.Tests/Ensamble/FormulaMultipleTests.cs` (complemento sintético; la regla no tiene caso en el documento y `MIXJulio` tiene 0 artículos así, research R12): entrada 1052 + ítem 80100 «Plato duplicado» × 2 con `FormulasAutorizadas` 2 y precio 25.00000 → ítem `ErrorConfiguracion`, insumos vacíos, costo 0.00000, precio 25.00000; las 14 MP y 90.27025 sin cambios; cuadre con N 6; `EsAplicable` false; `Motivos` contiene «el artículo Plato duplicado tiene 2 fórmulas autorizadas»; (b) **FR-016** (complemento sintético): entrada 1052 + ítem 80200 «Plato sin tipo» × 1 con `FormulasAutorizadas` 1 e insumo 80201 «Insumo sin tipo» cantidad 1.00000 y `ControlExistencias == null` → ítem `ErrorConfiguracion`, insumos vacíos, costo 0.00000; 14 MP y 90.27025 sin cambios; `EsAplicable` false; motivo «el artículo Plato sin tipo tiene el insumo Insumo sin tipo sin tipo de artículo»; una línea con `ControlExistencias == null` pero cantidad 0.00000 no provoca error. Ejecutar: **rojo**
- [X] T032 [US2] Completar en `CalculadoraEnsamble`: ítem `ErrorConfiguracion` fuera de MP, cuadre y existencias; motivo tras los de faltantes y antes del de cuadre; `EsAplicable` también exige ningún `ErrorConfiguracion`. regla FR-016 según data-model («algún insumo con Cantidad != 0 y ControlExistencias == null → ErrorConfiguracion») con su motivo. T031 en **verde** y T023–T030 siguen en verde (FR-011, FR-015, FR-016)

---

## Phase 7: Puertos, orquestador y adaptadores de legado (US1, US2)

- [X] T033 [P] [US1] Crear `Domain/Puertos/IFormulaciones.cs` (`Task<FormulacionArticulo> ObtenerAsync(int idArticulo, Cantidad cantidadTotal, CancellationToken ct)`), `ICatalogoArticulos.cs` y `IExistencias.cs` con las firmas de contracts/calculadora-ensamble.md (FR-003, FR-009, FR-014)
- [X] T034 [US1] Escribir `tests/Domain.Tests/Ensamble/ServicioCalculoEnsambleTests.cs` con NSubstitute alimentado por `Documento1052`: (a) con los 14 ítems sin agrupar, `ObtenerAsync` se llama una vez por artículo con la cantidad total (15709 → 6.00000); (b) `adicionales` se suman al artículo; (c) `ICatalogoArticulos` recibe los 10 ítems; `IExistencias` recibe bodega 59 y los 14 Ids de MP; (d) lista vacía, cantidad ≤ 0 o artículo ausente del catálogo → `ReglaNegocioException`; (e) resultado 90.27025 y aplicable. Crear `Domain/Ensamble/ServicioCalculoEnsamble.cs` con `CalcularAsync` que lanza `NotImplementedException`. Ejecutar: **rojo** (FR-001, FR-012)
- [X] T035 [US1] Implementar `ServicioCalculoEnsamble.CalcularAsync` según el contrato: concatenar, agrupar, validar; leer formulaciones por artículo y catálogo de todos los ítems; calcular los Ids de MP a consultar **antes** de llamar a la calculadora con la misma regla que ella: insumos de formulaciones con `FormulasAutorizadas == 1`, `ControlExistencias == true` y `Cantidad.Valor != 0` (ya redondeada); leer existencias de esos Ids; llamar a la calculadora. T034 en **verde** (FR-001, FR-009, FR-012)
- [X] T036 [US1] (tras T037) Crear `Infrastructure/Persistence/EnsambleCafDbContext.cs` con `DbSet` de solo lectura `Articulos`, `Formulaciones`, `Existencias`, `LineasFormulacion` y `OnModelCreating` que aplica las configuraciones de `Infrastructure/Legado/Configuraciones` (T037); e `Infrastructure/Legado/LegadoServiceCollectionExtensions.cs` con `AddLegado(IServiceCollection, IConfiguration)`: `UseSqlServer(GetConnectionString("Mix"), o => o.UseCompatibilityLevel(GetValue("Legado:CompatibilityLevel", 130)))`; agregar `"ConnectionStrings": { "Mix": "" }` y `"Legado": { "CompatibilityLevel": 130 }` a `appsettings.json` (cadena real en user-secrets); invocar en `Program.cs` (research R9, R10)
- [X] T037 [P] [US1] Crear los modelos de solo lectura en `Infrastructure/Legado/Modelos/` y su `IEntityTypeConfiguration` en `Infrastructure/Legado/Configuraciones/`, todos con `ToTable(..., t => t.ExcludeFromMigrations())` y solo las columnas indicadas (research R9, llaves verificadas): `ArticuloLegado` → `Gen_Articulo`, llave `IdArticulo`, `string? Nombre`, `decimal Costo`, `decimal Precio`, `DateTime? Debaja` · `FormulacionLegado` → `Pro_Formulacion`, llave `IdFormulacion`, `int IdArticulo`, `int? IdEstado`, `DateTime? Debaja`, navegación `Articulo` (`HasOne(...).WithMany().HasForeignKey(f => f.IdArticulo)`) · `ExistenciaLegado` → `Inv_Existencias`, llave (`IdEntidad`, `IdArticulo`), `decimal Cantidad` · `LineaFormulacionLegado` (resultado del SP) `HasNoKey().ToView(null)`, `int IdItemMP`, `string? ItemMp`, `decimal CantidadMP`, `decimal Costo`, `bool Gasto`, `bool? ControlExistencias` (ambos pueden venir NULL del SP, FR-016; al mapear a `Insumo`, `ItemMp ?? $"Artículo {IdItemMP}"`). Ninguno es entidad de dominio (constitución VIII)
- [X] T038 [US1] Implementar `Infrastructure/Legado/FormulacionesLegado.cs` (`IFormulaciones`) con LINQ: 1) `var n = await db.Formulaciones.AsNoTracking().CountAsync(f => f.IdArticulo == id && f.IdEstado == 4 && f.Debaja == null && f.Articulo.Debaja == null, ct)`; 0 o > 1 → `new FormulacionArticulo(n, [])` sin ejecutar el SP; 2) si es 1, **única excepción con SQL en string (constitución IX)**: `db.LineasFormulacion.FromSql($"exec Pro_ObtenerFormulacion @IdArticulo = {id}, @Cantidad = {cantidad.Valor}").AsNoTracking().ToListAsync(ct)` sin componer más operadores y sin `@IdEntidadSolicita`/`@Gasto`/`@ControlExistencias`; 3) precios con `db.Articulos.AsNoTracking().Where(a => idsMp.Contains(a.IdArticulo)).Select(a => new { a.IdArticulo, a.Precio }).ToDictionaryAsync(...)` (0 si falta); mapear a `Insumo` por constructor; el redondeo lo hacen `Cantidad`/`Monto` (FR-003, FR-015)
- [X] T039 [P] [US1] Implementar `Infrastructure/Legado/CatalogoArticulosLegado.cs` (`ICatalogoArticulos`): `db.Articulos.AsNoTracking().Where(a => ids.Contains(a.IdArticulo))` → `ArticuloCatalogo(a.IdArticulo, a.Nombre ?? "", new Monto(a.Costo), new Monto(a.Precio))` (FR-005, FR-014)
- [X] T040 [P] [US2] Implementar `Infrastructure/Legado/ExistenciasLegado.cs` (`IExistencias`): `db.Existencias.AsNoTracking().Where(e => e.IdEntidad == idBodega && ids.Contains(e.IdArticulo))` → diccionario `IdArticulo → new Cantidad(e.Cantidad)`; dentro de una transacción del `DbContext` EF la usa automáticamente (FR-009)
- [X] T041 [US1] Registrar en `AddLegado` `IFormulaciones → FormulacionesLegado`, `ICatalogoArticulos → CatalogoArticulosLegado`, `IExistencias → ExistenciasLegado` y `ServicioCalculoEnsamble` como `Scoped`; `dotnet build` sin errores. La verificación de que la migración no incluya DDL de tablas legadas (constitución VIII) se hace al crear la migración inicial en la feature 002

---

## Phase 8: Test manual de columnas del SP

- [X] T042 Escribir `tests/Features.Tests/Legado/LegadoManualTests.cs` con `[Trait("Category", "Manual")]`: construir `EnsambleCafDbContext` con `Environment.GetEnvironmentVariable("MIX_LEGADO_CONNECTION")` (fallar con mensaje claro si falta) y `FormulacionesLegado`; para 25523 × 2.00000 verificar: `FormulasAutorizadas == 1`, mapeo de `LineaFormulacionLegado` sin excepción, línea 635 con `Cantidad == 0.00498m`, línea 1578 (01BATCH) con `ControlExistencias == false`, todas las líneas con `Nombre` no vacío; además `CatalogoArticulosLegado` y `ExistenciasLegado` (bodega 59, Ids del 1052) consultan sin error contra el esquema real; no comparar costos (research R13). Ejecutar con `dotnet test tests/Features.Tests --filter "Category=Manual"` contra `MIXJulio` y registrar el resultado (FR-003, FR-015)
- [X] T043 Verificar que `dotnet test --filter "Category!=Manual"` excluye T042; si existe pipeline de CI en el repositorio, aplicar ese filtro; si no, queda documentado en `specs/001-calculo-materias-primas/quickstart.md` §1

---

## Phase 9: Polish y validación manual (quickstart)

- [X] T044 [P] Verificar principios X y IX: búsqueda de `Math.Round(` en `*.cs` → solo `Domain/Comun/Redondeo.cs`; búsqueda de `FromSql`, `SqlQuery` y `ExecuteSql` → solo la llamada a `Pro_ObtenerFormulacion` en `Infrastructure/Legado/FormulacionesLegado.cs`
- [X] T045 [P] Verificar principio III y stack: `dotnet list Domain/Domain.csproj package` sin paquetes; EF Core SqlServer y Design 10.0.14; no existe `Controllers/`
- [X] T046 [P] Revisar que todo test con Ids ≥ 80000 o existencias sintéticas tenga el comentario de complemento de research R14 (`tests/Domain.Tests/**`)
- [X] T047 Validación manual de forma contra `MIXJulio` (quickstart §3.2–3.3): consulta de artículos con más de una fórmula autorizada (esperado 0 filas al 2026-10-26); cálculo de los ítems del 1052 en 59 → 10 ítems (6/4) y 14 MP; en 269 → faltante de Pan Q0.50 con requerido 24.00000. No comparar montos. Registrar en el PR (FR-007, FR-009, FR-015)
- [X] T048 Medición SC-006 (quickstart §3.4): calcular los 15 ítems del 1053 en la bodega 59 contra `MIXJulio` tres veces y registrar los tiempos; objetivo < 2 s en las tres. Registrar en el PR (SC-006)
- [X] T049 `dotnet test --filter "Category!=Manual"` en verde en toda la solución

---

## Dependencies & Execution Order

```text
Setup (T001–T009)
  → Foundational (T010–T022)        redondeo verde, tipos, datos
    → Tests dorados rojos (T023–T026)
      → Calculadora verde (T027 US1 → T028 US2)
        → Cuadre (T029 → T030, US3)
          → Fórmula múltiple (T031 → T032)
            → Puertos y adaptadores (T033–T041)
              → Test manual del SP (T042–T043)
                → Polish y validación manual (T044–T049)
```

- Rojo antes de verde: T010→T012, T011→T013, T023/T024→T027, T025/T026→T028, T029→T030,
  T031→T032, T034→T035.
- T042 requiere `MIX_LEGADO_CONNECTION`; T047 y T048 requieren acceso a `MIXJulio`.

## Parallel Examples

```text
Phase 1: T003, T004
Phase 2: T010, T011 · luego T015, T016, T017, T018 · y T020, T021, T022
Phase 3: T023, T024, T025, T026
Phase 7: T033, T037 · luego T036 · luego T039, T040 (T038 tras T036)
Phase 9: T044, T045, T046
```

## Implementation Strategy

1. **MVP**: Setup + Foundational + T023–T028 → cálculo e existencias correctos de 1052/1053 en dominio.
2. **+ Cuadre y fórmula múltiple** (T029–T032): veredicto completo.
3. **+ Legado** (T033–T041): cálculo real contra Mix3.
4. **+ Validación** (T042–T049): forma del SP, datos de `MIXJulio` y tiempo.

## Cobertura de requisitos

| Requisito | Tareas |
|---|---|
| FR-001 suma por artículo | T020, T023, T026, T034, T035 |
| FR-003 fórmula para la cantidad total | T015, T027, T038, T042 |
| FR-004 omitir 0 y sin control | T023(f), T024, T027 |
| FR-005 sin fórmula | T023(a), T024, T027, T039 |
| FR-006 5 decimales | T010–T014, T023(b,e) |
| FR-007 consolidar (artículo, gasto) | T023(d), T026, T027, T047 |
| FR-008 detalle por ítem | T023(b), T027 |
| FR-009 existencias y faltantes | T025, T026, T028, T040, T047 |
| FR-010 cuadre | T029, T030 |
| FR-011 veredicto | T025, T028, T030, T032 |
| FR-012 determinista, sin escrituras | T034, T035 (puertos solo lectura) |
| FR-014 precio de catálogo | T020, T023(c), T027, T039 |
| FR-015 fórmula múltiple | T031, T032, T038, T042, T047 |
| SC-001 a SC-005 | T023, T025, T026, T029, T031 |
| SC-006 < 2 s | T048 |
