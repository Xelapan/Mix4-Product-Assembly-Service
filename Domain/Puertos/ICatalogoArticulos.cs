using mix4_product_assembly_service.Domain.Calculo;

namespace mix4_product_assembly_service.Domain.Puertos;

/// <summary>Lectura del catálogo de artículos.</summary>
public interface ICatalogoArticulos
{
    /// <summary>Nombre, costo y precio de catálogo (Gen_Articulo) de los artículos pedidos.</summary>
    Task<IReadOnlyDictionary<int, ArticuloCatalogo>> ObtenerAsync(IReadOnlyCollection<int> idsArticulo, CancellationToken ct);
}
