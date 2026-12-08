namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>Modelo de solo lectura de <c>Gen_Articulo</c>. No es entidad de dominio.</summary>
public sealed class Articulo
{
    public int IdArticulo { get; set; }
    public string? Nombre { get; set; }
    public decimal Costo { get; set; }
    public decimal Precio { get; set; }
    public DateTime? Debaja { get; set; }
    public string? AliasPos { get; set; }
    public int? IdCategoriaArticulo { get; set; }
    public string? IdCategoriaPos { get; set; }
}
