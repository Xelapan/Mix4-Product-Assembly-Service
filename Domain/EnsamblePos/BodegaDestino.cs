using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

public sealed record BodegaDestino
{
    public int IdEntidad { get; }

    public BodegaDestino(int idEntidad)
    {
        if (idEntidad <= 0)
            throw new ReglaNegocioException("El ID de bodega destino debe ser mayor que 0.");

        IdEntidad = idEntidad;
    }
}
