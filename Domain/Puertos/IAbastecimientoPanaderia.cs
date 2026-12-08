namespace mix4_product_assembly_service.Domain.Puertos;

/// <summary>
/// Resuelve la panadería hermana de una cafetería y qué materias primas están cubiertas por traslado automático.
/// </summary>
public interface IAbastecimientoPanaderia
{
    Task<int?> ObtenerPanaderiaHermanaAsync(int idCafeteria, CancellationToken ct = default);
    Task<IReadOnlySet<int>> ObtenerArticulosCubiertosAsync(IReadOnlyCollection<int> idsArticulos, CancellationToken ct = default);
}
