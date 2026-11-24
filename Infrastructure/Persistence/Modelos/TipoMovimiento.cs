namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

public sealed class TipoMovimiento
{
    public int IdTipoMov { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Efecto sobre la existencia: negativo es salida, positivo es entrada.</summary>
    public int Factor { get; set; }
    public DateTime? Debaja { get; set; }
}
