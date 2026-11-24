namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>
/// Modelo de lectura de <c>Gen_Multiplos</c> de Mix3 para resolver la unidad de medida por defecto del artículo.
/// Solo se mapean las columnas requeridas para el join.
/// </summary>
public sealed class UnidadArticulo
{
    public int IdArticulo { get; set; }
    public int IdUnidadMedida { get; set; }
    public int IdTipoMultiplo { get; set; }
}
