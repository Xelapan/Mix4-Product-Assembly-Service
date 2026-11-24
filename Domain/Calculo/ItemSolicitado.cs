using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo;

/// <summary>Artículo y cantidad que recibe el cálculo; puede repetirse y se suma por artículo.</summary>
public sealed record ItemSolicitado
{
    public int IdArticulo { get; }
    public Cantidad Cantidad { get; }

    public ItemSolicitado(int idArticulo, Cantidad cantidad)
    {
        if (cantidad.Valor <= 0)
            throw new ReglaNegocioException($"La cantidad del artículo {idArticulo} debe ser mayor que 0.");
        IdArticulo = idArticulo;
        Cantidad = cantidad;
    }
}
