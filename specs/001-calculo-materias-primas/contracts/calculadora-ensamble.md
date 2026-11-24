# Contract: cálculo de ensamble (API interna de dominio)

Sin endpoints HTTP en esta feature. El contrato es la API pública del proyecto `Domain` que consumen
las features 002, 003 y aplicación, más los puertos que implementa `Infrastructure/Legado`. Las firmas
C# son referencia de cómo puede funcionar.

## Servicio de dominio

```csharp
namespace mix4_product_assembly_service.Domain.Ensamble;

public sealed class ServicioCalculoEnsamble(
    IFormulaciones formulaciones, ICatalogoArticulos catalogo, IExistencias existencias)
{
    // Agrupa items + adicionales por artículo, lee formulaciones, catálogo de todos los ítems y
    // existencias de las MP, y calcula. No escribe nada.
    // ReglaNegocioException si la lista queda vacía o algún artículo no está en el catálogo.
    public Task<ResultadoCalculo> CalcularAsync(
        int idBodega,
        IEnumerable<ItemSolicitado> items,
        IEnumerable<ItemSolicitado>? adicionales = null,
        CancellationToken ct = default);
}

public static class CalculadoraEnsamble
{
    // Pura: sin E/S, determinista. Entrada ya agrupada por artículo.
    public static ResultadoCalculo Calcular(int idBodega, EntradaCalculo entrada);
}
```

## Puertos (`Domain/Puertos`)

```csharp
public interface IFormulaciones
{
    // Número de fórmulas autorizadas del artículo (mismos filtros que Pro_ObtenerFormulacion) y, si es
    // exactamente 1, sus insumos para la cantidad total (el SP ya escala por rendimiento y convierte
    // unidades). 0 fórmulas → insumos vacíos. > 1 → insumos vacíos (no se ejecuta el SP).
    // Incluye líneas sin control de existencias y en 0; la calculadora las filtra.
    Task<FormulacionArticulo> ObtenerAsync(int idArticulo, Cantidad cantidadTotal, CancellationToken ct);
}

public interface ICatalogoArticulos
{
    // Nombre, costo y precio de catálogo (Gen_Articulo) de los artículos pedidos.
    Task<IReadOnlyDictionary<int, ArticuloCatalogo>> ObtenerAsync(IReadOnlyCollection<int> idsArticulo, CancellationToken ct);
}

public interface IExistencias
{
    // Existencia por artículo en la bodega (Inv_Existencias). Sin fila = no aparece (= 0).
    // Si hay transacción ambiente del DbContext, la usa.
    Task<IReadOnlyDictionary<int, Cantidad>> ObtenerAsync(int idBodega, IReadOnlyCollection<int> idsArticulo, CancellationToken ct);
}
```

## Garantías

| Garantía | Verificación |
|---|---|
| Cifras a 5 decimales AwayFromZero en cada paso | `RedondeoTests`, casos 1052/1053 |
| Sin escrituras | Los puertos solo exponen lecturas |
| Precio de todo ítem = catálogo; costo formulado o de catálogo | `Documento1052Tests`, `FiltrosTests` |
| 1052 Esperanza: 10 ítems (6/4), 14 MP, 90.27025 / 90.27024, aplicable | `Documento1052Tests`, `ServicioCalculoEnsambleTests` |
| 1052 Parque Central: faltan 24.00000 Pan Q0.50, no aplicable | `ExistenciasTests` |
| 1053: 13/2 ítems, 23 líneas, 87.20401, faltan 3.62525 frijol colorado | `Documento1053Tests` |
| Cuadre fuera de tolerancia → no aplicable con motivo | `CuadreTests` (sintético complementario) |
| Fórmula múltiple → ítem `ErrorConfiguracion`, resto calculado, no aplicable | `FormulaMultipleTests` (sintético complementario) |
| Columnas y tipos reales de `Pro_ObtenerFormulacion` y de los modelos de lectura | `LegadoManualTests` (Manual, fuera del CI) |

Implementaciones en `Infrastructure/Legado`: `FormulacionesLegado`, `CatalogoArticulosLegado`,
`ExistenciasLegado`, con LINQ sobre modelos de solo lectura; solo el SP usa `FromSql` (research R9).

## Registro DI (web)

`services.AddLegado(configuration)` registra `EnsambleCafDbContext`, los tres adaptadores como
`Scoped` y `ServicioCalculoEnsamble`.
