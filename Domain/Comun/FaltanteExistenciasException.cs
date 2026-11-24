using mix4_product_assembly_service.Domain.Calculo;

namespace mix4_product_assembly_service.Domain.Comun;

/// <summary>
/// La aplicación se rechaza porque faltan existencias de una o más materias primas.
/// Lleva la lista completa de <see cref="Faltante"/> (artículo, requerido, existencia y falta) para que la respuesta
/// 422 la entregue tal cual.
/// </summary>
public sealed class FaltanteExistenciasException : Exception
{
    public IReadOnlyList<Faltante> Faltantes { get; }

    public FaltanteExistenciasException(IReadOnlyList<Faltante> faltantes) : base(ArmarMensaje(faltantes))
    {
        Faltantes = faltantes;
    }

    /// <summary>«faltan 24.00000 Pan Q0.50», o varios unidos por «, ».</summary>
    private static string ArmarMensaje(IReadOnlyList<Faltante> faltantes) =>
        "faltan " + string.Join(", ", faltantes.Select(f => $"{f.Falta} {f.Nombre}"));
}
