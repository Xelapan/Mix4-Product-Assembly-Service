namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>
/// Modelo de <c>Inv_Existencias</c>: se lee y, al aplicar un ensamble, se escribe. Mapea solo
/// <c>IdEntidad</c>, <c>IdArticulo</c> y <c>Cantidad</c>, las tres columnas que devuelve la lectura con bloqueo. No es
/// entidad de dominio.
/// </summary>
public sealed class Existencia
{
    public int IdEntidad { get; set; }
    public int IdArticulo { get; set; }
    public decimal Cantidad { get; set; }
}
