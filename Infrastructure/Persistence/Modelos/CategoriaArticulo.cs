namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>Modelo de solo lectura de <c>Gen_CategoriaArticulo</c>. No es entidad de dominio.</summary>
public sealed class CategoriaArticulo
{
    public int IdCategoriaArticulo { get; set; }
    public int? IdPadre { get; set; }
    public string? Uuid { get; set; }
    public DateTime? Debaja { get; set; }
}
