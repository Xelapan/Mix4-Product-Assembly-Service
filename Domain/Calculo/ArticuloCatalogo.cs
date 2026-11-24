using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo;

/// <summary>Nombre, costo y precio de catálogo de un artículo.</summary>
public sealed record ArticuloCatalogo(int IdArticulo, string Nombre, Monto Costo, Monto Precio);
