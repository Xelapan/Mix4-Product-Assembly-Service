using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Puertos;

/// <summary>Lectura de existencias por bodega.</summary>
public interface IExistencias
{
    /// <summary>
    /// Existencia por artículo en la bodega (Inv_Existencias). Sin fila = no aparece (= 0).
    /// Si hay transacción ambiente del DbContext, la usa.
    /// </summary>
    Task<IReadOnlyDictionary<int, Cantidad>> ObtenerAsync(int idBodega, IReadOnlyCollection<int> idsArticulo, CancellationToken ct);
}
