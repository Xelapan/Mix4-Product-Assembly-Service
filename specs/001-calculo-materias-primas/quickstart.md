# Quickstart: validar el cálculo de materias primas

## Prerrequisitos

- .NET SDK 10.
- Para la validación manual: acceso de solo lectura a `MIXJulio` y la cadena en la variable de entorno
  `MIX_LEGADO_CONNECTION` (o user-secrets `ConnectionStrings:Mix` para la app). Nunca en archivos
  versionados.

## 1 · Tests automáticos (CI)

```powershell
dotnet test --filter "Category!=Manual"
```

Resultado esperado: todo en verde, incluidos:

| Test | Comprueba |
|---|---|
| `RedondeoTests` | 0.004976 → 0.00498; 0.000005 → 0.00001 (AwayFromZero, no ToEven) |
| `Documento1052_*` | 10 ítems (6 con fórmula, 4 sin), costos unitarios 9.19548 · 8.99391 · 1.76470 · 0.53285 · 0.40656 · 0.44244, precios de catálogo, 14 MP, total 90.27025, formulado 90.27024, aplicable |
| `ExistenciasTests` | Parque Central: un faltante 24.00000 Pan Q0.50, no aplicable |
| `Documento1053Tests` | 13 + 2 ítems, 23 líneas (sandía y sandía (Gasto)), 87.20401, faltan 3.62525 frijol colorado |
| `CuadreTests` | 1052 0.00001 ≤ 0.00006; 1053 87.20401 vs 87.20404 (derivado), 0.00003 ≤ 0.00013; fuera de tolerancia → no aplicable |
| `FormulaMultipleTests` | ítem `ErrorConfiguracion`, resto calculado, motivo y no aplicable |

Datos: `tests/Domain.Tests/Datos/*` ([research.md](./research.md) R8, R14).

## 2 · Reglas de arquitectura

- `Domain/Domain.csproj` sin `PackageReference` (`dotnet list Domain/Domain.csproj package`).
- `Math.Round(` solo en `Domain/Comun/Redondeo.cs`.
- No existe la carpeta `Controllers/` ni `WeatherForecast.cs`.
- `Microsoft.EntityFrameworkCore.SqlServer` y `.Design` en 10.0.14.

## 3 · Validación manual contra MIXJulio (solo lectura; forma, no montos)

Los costos de `MIXJulio` difieren del documento (p. ej. chuleta ahumada 35.26782 vs 26.78551): **no
se comparan montos**.

1. **Columnas y tipos del SP**:
   ```powershell
   dotnet test tests/Features.Tests --filter "Category=Manual"
   ```
   Esperado: mapeo sin error; aceite 635 `CantidadMP` 0.004976 → 0.00498; `01BATCH` (1578)
   `ControlExistencias = false`; Chuleta con `FormulasAutorizadas = 1` (research R13).
2. **Fórmulas múltiples** (consulta de lectura):
   ```sql
   select f.IdArticulo, max(p.Nombre) Nombre, count(*) Formulas
   from Pro_Formulacion f join Gen_Articulo p on p.IdArticulo = f.IdArticulo
   where f.IdEstado = 4 and f.Debaja is null and p.Debaja is null
   group by f.IdArticulo having count(*) > 1;
   ```
   Esperado al 2026-10-26: 0 filas. Cualquier fila es un artículo que el cálculo marcará como error de
   configuración.
3. **Forma del 1052**: calcular los ítems del 1052 en la bodega 59 → 10 ítems (6 con fórmula, 4 sin),
   **14 materias primas**; en la bodega 269 (Cafeteria Parque Central) → faltante de **Pan Q0.50**
   (la cantidad exacta depende de la existencia actual; el requerido debe ser 24.00000).
4. **Tiempo (SC-006)**: calcular los 15 ítems del 1053 en la bodega 59 tres veces y registrar el
   tiempo de cada una; objetivo < 2 s en todas. Registrar resultado en el PR.
