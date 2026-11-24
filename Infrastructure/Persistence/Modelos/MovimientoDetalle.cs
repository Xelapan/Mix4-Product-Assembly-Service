namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>Modelo de escritura de <c>Inv_MovimientoDetalle</c>. No es entidad de dominio.</summary>
public sealed class MovimientoDetalle
{
    public int IdMovInventario { get; set; }
    public int IdArticulo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal Precio { get; set; }
    public decimal Costo { get; set; }
}
