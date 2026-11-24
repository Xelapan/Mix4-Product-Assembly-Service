namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

public sealed class OpcionFila
{
    public string IdOpcion { get; set; } = string.Empty;
    public int IdArticulo { get; set; }
    public string? Nombre { get; set; }
    public string? AliasPos { get; set; }
}
