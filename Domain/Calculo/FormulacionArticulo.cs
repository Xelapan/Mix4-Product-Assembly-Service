namespace mix4_product_assembly_service.Domain.Calculo;

/// <summary>Fórmulas autorizadas del artículo y, si es exactamente una, sus insumos.</summary>
public sealed record FormulacionArticulo(int FormulasAutorizadas, IReadOnlyList<Insumo> Insumos)
{
    public static FormulacionArticulo SinFormula { get; } = new(0, []);
}
