namespace mix4_product_assembly_service.Domain.EnsamblePos;

public sealed record ConfiguracionPlatillo(
    int IdPlatillo,
    bool TieneFormulaAutorizada,
    IReadOnlyDictionary<string, IReadOnlySet<int>> OpcionesPorTipo)
{
    public bool EsPlatoFuerte => TieneFormulaAutorizada && OpcionesPorTipo.Count > 0;

    public bool PermiteOpcion(string idOpcionTipo, int idArticulo)
    {
        if (string.IsNullOrWhiteSpace(idOpcionTipo))
            return false;

        foreach (var (tipo, articulos) in OpcionesPorTipo)
        {
            if (string.Equals(tipo.Trim(), idOpcionTipo.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return articulos.Contains(idArticulo);
            }
        }

        return false;
    }
}
