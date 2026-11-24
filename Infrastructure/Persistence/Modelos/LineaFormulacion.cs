namespace mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

/// <summary>
/// Fila del resultado de <c>Pro_ObtenerFormulacion</c> (sin llave, no es una tabla). Solo las columnas usadas.
/// <see cref="ItemMp"/> y <see cref="ControlExistencias"/> pueden venir NULL.
/// </summary>
public sealed class LineaFormulacion
{
    public int IdItemMP { get; set; }
    public string? ItemMp { get; set; }
    public decimal CantidadMP { get; set; }
    public decimal Costo { get; set; }
    public bool Gasto { get; set; }
    public bool? ControlExistencias { get; set; }
}
