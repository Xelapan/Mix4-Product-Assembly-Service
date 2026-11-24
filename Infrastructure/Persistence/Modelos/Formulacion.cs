namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>Modelo de solo lectura de <c>Pro_Formulacion</c>. No es entidad de dominio.</summary>
public sealed class Formulacion
{
    public int IdFormulacion { get; set; }
    public int IdArticulo { get; set; }
    public int? IdEstado { get; set; }
    public DateTime? Debaja { get; set; }
    public Articulo Articulo { get; set; } = null!;
}
