namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

/// <summary>
/// Materias primas que descargó el egreso del ensamble. <see cref="Descargado"/> es <c>false</c> en un
/// borrador (todavía no hay egreso): sin líneas y con total 0.00000.
/// </summary>
public sealed record MateriasPrimasDescargadasDto
{
    public int IdEnsamblePos { get; init; }
    public int? IdEgreso { get; init; }
    public bool Descargado { get; init; }
    public IReadOnlyList<LineaMateriaPrimaDto> Lineas { get; init; } = [];
    public decimal Total { get; init; }
}

/// <summary>Línea del egreso. <see cref="Monto"/> = A5(cantidad × costo); se calcula en memoria con <c>Monto</c>, no en SQL.</summary>
public sealed record LineaMateriaPrimaDto
{
    public int IdArticulo { get; init; }
    public string Articulo { get; init; } = string.Empty;
    public string Unidad { get; init; } = string.Empty;
    public decimal Cantidad { get; init; }
    public decimal Costo { get; init; }
    public decimal Monto { get; init; }
}

/// <summary>
/// Fila de lectura de una línea del egreso: <c>Inv_MovimientoDetalle</c> con el nombre de <c>Gen_Articulo</c>. Es el origen
/// de <c>ProjectTo</c>; los modelos de MIX3 no tienen navegación entre sí, así que la une la consulta.
/// </summary>
public sealed class LineaMateriaPrimaFila
{
    public int IdArticulo { get; set; }
    public string Articulo { get; set; } = string.Empty;
    public string Unidad { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal Costo { get; set; }
}
