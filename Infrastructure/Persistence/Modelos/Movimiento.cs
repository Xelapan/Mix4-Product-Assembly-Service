namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>
/// Modelo de escritura de <c>Inv_Movimiento</c>. Solo las columnas que escribe la
/// aplicación del ensamble; el resto de la tabla se queda con sus valores por defecto. No es entidad de dominio.
/// </summary>
public sealed class Movimiento
{
    public int IdMovInventario { get; set; }
    public DateTime Fecha { get; set; }
    public decimal TotalCosto { get; set; }
    public decimal TotalPrecio { get; set; }
    public int IdBodega { get; set; }
    public int IdEntidad { get; set; }
    public int IdTipoMov { get; set; }
    public int Estado { get; set; }
    public string Observaciones { get; set; } = string.Empty;
    public Guid IdUsuario { get; set; }
    public string NoFactura { get; set; } = string.Empty;
    public string Serie { get; set; } = string.Empty;
    public decimal Iva { get; set; }
    public decimal Isr { get; set; }
    public bool Reclasificado { get; set; }
    public int IdArea { get; set; }
}
