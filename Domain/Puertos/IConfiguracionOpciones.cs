using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Domain.Puertos;

public interface IConfiguracionOpciones
{
    Task<ConfiguracionPlatillo> ObtenerAsync(int idPlatillo, CancellationToken ct = default);
}
