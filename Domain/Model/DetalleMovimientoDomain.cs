using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Model;

/// <summary>Renglón de un <see cref="MovimientoDomain"/>: un artículo con su cantidad, precio de catálogo y costo.</summary>
public sealed class DetalleMovimientoDomain
{
    public int IdArticulo { get; private set; }
    public Cantidad Cantidad { get; private set; }
    public Monto Precio { get; private set; }
    public Monto Costo { get; private set; }

    internal DetalleMovimientoDomain(int idArticulo, Cantidad cantidad, Monto precio, Monto costo)
    {
        IdArticulo = idArticulo;
        Cantidad = cantidad;
        Precio = precio;
        Costo = costo;
    }
}
