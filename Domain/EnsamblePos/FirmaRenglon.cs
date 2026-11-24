using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

public sealed record FirmaRenglon
{
    public string Valor { get; }

    internal FirmaRenglon(string valor)
    {
        Valor = valor;
    }

    public static FirmaRenglon DesdeValor(string valor) => new(valor);

    public static FirmaRenglon De(int idPlatillo, IEnumerable<OpcionElegida> opciones)
    {
        var articulosOrdenados = opciones
            .OrderBy(o => o.IdOpcionTipo, StringComparer.Ordinal)
            .Select(o => o.IdArticulo);

        var firma = $"{idPlatillo}|{string.Join(",", articulosOrdenados)}";

        if (firma.Length > 400)
            throw new ReglaNegocioException("La firma del renglón supera los 400 caracteres permitidos.");

        return new FirmaRenglon(firma);
    }
}
