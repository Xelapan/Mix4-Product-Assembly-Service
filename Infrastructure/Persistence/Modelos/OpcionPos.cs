namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

public sealed class OpcionPos
{
    public string IdOpcion { get; set; } = string.Empty;
    public string IdArticulo { get; set; } = string.Empty;
    public string IdOpcionTipo { get; set; } = string.Empty;
    public string? IdArticuloPadre { get; set; }
    public DateTime? Debaja { get; set; }
}
