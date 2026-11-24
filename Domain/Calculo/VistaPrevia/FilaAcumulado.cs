using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo.VistaPrevia;

/// <summary>
/// Materia prima consolidada por (artículo, gasto) de la vista «Acumulado».
/// EsteRenglon = A5(Total − EnEnsamblePos); Existencia es null en la línea de gasto; Falta solo si Estado es Faltante.
/// </summary>
public sealed record FilaAcumulado(
    int IdArticulo,
    string Nombre,
    bool Gasto,
    Cantidad EnEnsamblePos,
    Cantidad EsteRenglon,
    Cantidad Total,
    Monto Costo,
    Monto Monto,
    Cantidad? Existencia,
    EstadoFila Estado,
    Cantidad? Falta);
