using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

public sealed record OpcionElegida
{
    public string IdOpcionTipo { get; init; }
    public int IdArticulo { get; init; }

    private OpcionElegida()
    {
        IdOpcionTipo = string.Empty;
    }

    public OpcionElegida(string idOpcionTipo, int idArticulo)
    {
        if (string.IsNullOrWhiteSpace(idOpcionTipo))
            throw new ReglaNegocioException("El tipo de opción no puede estar vacío.");

        var normalizado = idOpcionTipo.Trim().ToUpperInvariant();
        if (normalizado.Length > 36)
            throw new ReglaNegocioException("El tipo de opción no puede superar los 36 caracteres.");

        if (idArticulo <= 0)
            throw new ReglaNegocioException("El artículo de la opción debe ser mayor que 0.");

        IdOpcionTipo = normalizado;
        IdArticulo = idArticulo;
    }
}
