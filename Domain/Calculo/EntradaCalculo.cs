using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo;

/// <summary>Datos ya leídos que recibe la calculadora pura. Existencia ausente = 0.</summary>
public sealed record EntradaCalculo(
    IReadOnlyList<ItemSolicitado> Items,
    IReadOnlyDictionary<int, FormulacionArticulo> Formulaciones,
    IReadOnlyDictionary<int, ArticuloCatalogo> Catalogo,
    IReadOnlyDictionary<int, Cantidad> Existencias,
    int? IdPanaderiaHermana = null,
    IReadOnlySet<int>? ArticulosCubiertosPorPanaderia = null);
