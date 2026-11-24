namespace mix4_product_assembly_service.Domain.Comun;

/// <summary>
/// Único punto de redondeo del sistema: 5 decimales, la mitad se aleja del cero (igual que ROUND de SQL).
/// </summary>
public static class Redondeo
{
    public static decimal A5(decimal valor) => Math.Round(valor, 5, MidpointRounding.AwayFromZero);
}
