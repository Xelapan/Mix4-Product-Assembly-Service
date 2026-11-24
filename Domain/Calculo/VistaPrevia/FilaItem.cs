using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo.VistaPrevia;

/// <summary>
/// Ítem de la vista «Por ítem». SoloIngreso = el ítem no tiene fórmula (<see cref="EstadoItem.SinFormula"/>);
/// EsDelRenglon = lo aporta el renglón en captura; TieneFaltante = algún insumo está en faltante.
/// </summary>
public sealed record FilaItem(
    int IdArticulo,
    string Nombre,
    Cantidad Cantidad,
    EstadoItem Estado,
    bool SoloIngreso,
    Monto CostoUnitario,
    Monto SumaInsumos,
    bool EsDelRenglon,
    bool TieneFaltante,
    IReadOnlyList<FilaInsumo> Insumos);
