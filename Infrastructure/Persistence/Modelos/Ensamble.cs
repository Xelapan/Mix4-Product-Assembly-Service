namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>Modelo de escritura de <c>Pro_Ensamble</c>: une el ingreso con el egreso. No es entidad de dominio.</summary>
public sealed class Ensamble
{
    public int IdEnsamble { get; set; }
    public int IdIngreso { get; set; }
    public int? IdEgreso { get; set; }
}
