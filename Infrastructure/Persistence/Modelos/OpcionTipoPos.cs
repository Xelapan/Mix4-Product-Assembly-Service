namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

public sealed class OpcionTipoPos
{
    public Guid IdOpcionTipo { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateTime? Debaja { get; set; }
}
