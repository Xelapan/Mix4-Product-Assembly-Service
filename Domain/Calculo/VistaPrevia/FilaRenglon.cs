using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo.VistaPrevia;

/// <summary>Opción elegida de un renglón tal como la recibe <see cref="ConstructorVistaPrevia.ConstruirRenglones"/>.</summary>
public sealed record OpcionDeRenglon(string IdOpcionTipo, int IdArticulo);

/// <summary>Renglón guardado (<paramref name="IdRenglon"/> con valor) o en captura (null) que se valora en la vista previa.</summary>
public sealed record RenglonSolicitado(
    int? IdRenglon, int IdPlatillo, Cantidad Cantidad, IReadOnlyList<OpcionDeRenglon> Opciones);

/// <summary>Estado y faltante del ítem de una opción, tomados de la fila «Por ítem» del artículo.</summary>
public sealed record FilaOpcionRenglon(string IdOpcionTipo, int IdArticulo, EstadoItem Estado, bool TieneFaltante);

/// <summary>
/// Renglón de la vista previa. Costo = A5(cantidad × (costo unitario del platillo + Σ costo unitario de sus opciones));
/// Estado es el del platillo y TieneFaltante es verdadero si el platillo o alguna opción tiene faltante.
/// </summary>
public sealed record FilaRenglon(
    int? IdRenglon,
    int IdPlatillo,
    Cantidad Cantidad,
    Monto Costo,
    EstadoItem Estado,
    bool TieneFaltante,
    IReadOnlyList<FilaOpcionRenglon> Opciones);
