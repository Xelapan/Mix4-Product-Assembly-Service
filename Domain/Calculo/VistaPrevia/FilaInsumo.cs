using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo.VistaPrevia;

/// <summary>Insumo de un ítem con fórmula (vista «Por ítem»); ConFaltante marca su materia prima en faltante.</summary>
public sealed record FilaInsumo(
    int IdArticulo,
    string Nombre,
    bool Gasto,
    Cantidad Cantidad,
    Monto Costo,
    Monto Monto,
    bool ConFaltante);
