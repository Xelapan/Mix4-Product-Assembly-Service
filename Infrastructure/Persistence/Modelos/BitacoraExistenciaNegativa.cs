namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>
/// Modelo de escritura de <c>Inv_BitacoraExistenciasNegativas</c>: una fila por cada
/// existencia que queda negativa tras un movimiento. No es entidad de dominio.
/// </summary>
public sealed class BitacoraExistenciaNegativa
{
    public int Id { get; set; }
    public int IdMovInventario { get; set; }
    public int IdArticulo { get; set; }
    public int IdEntidad { get; set; }
    public decimal Cantidad { get; set; }
    public DateTime FechaOperacion { get; set; }
}
