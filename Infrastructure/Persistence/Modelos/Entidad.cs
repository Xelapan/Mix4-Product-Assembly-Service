namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

public sealed class Entidad
{
    public int IdEntidad { get; set; }
    public string? Nombre { get; set; }
    public string? Codigo { get; set; }
    public int? IdTipoEntidad { get; set; }
    public int? IdEmpresa { get; set; }
    public int? IdPadre { get; set; }
    public DateTime? Debaja { get; set; }
}
