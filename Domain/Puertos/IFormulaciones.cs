using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;

namespace mix4_product_assembly_service.Domain.Puertos;

/// <summary>Lectura de las fórmulas autorizadas de un artículo.</summary>
public interface IFormulaciones
{
    /// <summary>
    /// Número de fórmulas autorizadas del artículo (mismos filtros que Pro_ObtenerFormulacion) y, si es
    /// exactamente 1, sus insumos para la cantidad total (el SP ya escala por rendimiento y convierte
    /// unidades). 0 fórmulas → insumos vacíos. &gt; 1 → insumos vacíos (no se ejecuta el SP).
    /// Incluye líneas sin control de existencias y en 0; la calculadora las filtra.
    /// </summary>
    Task<FormulacionArticulo> ObtenerAsync(int idArticulo, Cantidad cantidadTotal, CancellationToken ct);

    /// <summary>
    /// Lo mismo que <see cref="ObtenerAsync"/> para varios (artículo, cantidad) en una sola pasada, para que el adaptador
    /// pueda resolver el conteo de fórmulas y los precios de todos los artículos con una lectura cada uno. Devuelve una
    /// formulación por elemento de <paramref name="items"/>, en el mismo orden.
    /// </summary>
    Task<IReadOnlyList<FormulacionArticulo>> ObtenerVariasAsync(IReadOnlyList<ItemSolicitado> items, CancellationToken ct);
}
