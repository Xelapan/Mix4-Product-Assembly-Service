using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo;

/// <summary>
/// Línea de la fórmula para la cantidad total del ítem, tal como la entrega Pro_ObtenerFormulacion.
/// ControlExistencias null = artículo sin tipo.
/// </summary>
public sealed record Insumo(
    int IdArticulo,
    string Nombre,
    Cantidad Cantidad,
    Monto Costo,
    Monto Precio,
    bool Gasto,
    bool? ControlExistencias);
