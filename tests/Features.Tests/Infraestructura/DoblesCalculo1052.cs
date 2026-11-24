using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Puertos;

namespace Features.Tests.Infraestructura;

/// <summary>
/// Fórmulas del ensamble 1052 (<c>tests/Domain.Tests/Datos/EnsamblePos1052.cs</c>, enlazado) en lugar de
/// <c>Pro_ObtenerFormulacion</c>, que no existe en el contenedor. Los 4 ítems sin fórmula devuelven
/// <see cref="FormulacionArticulo.SinFormula"/>. <paramref name="reemplazos"/> sustituye la fórmula de un artículo
/// (error de configuración, fórmula sintética del descuadre) sin tocar los datos compartidos.
/// </summary>
internal sealed class FormulacionesDoble1052(IReadOnlyDictionary<int, FormulacionArticulo>? reemplazos = null) : IFormulaciones
{
    public Task<FormulacionArticulo> ObtenerAsync(int idArticulo, Cantidad cantidadTotal, CancellationToken ct)
    {
        if (reemplazos is not null && reemplazos.TryGetValue(idArticulo, out var reemplazo))
            return Task.FromResult(reemplazo);

        return Task.FromResult(EnsamblePos1052.Formulaciones.TryGetValue(idArticulo, out var formulacion)
            ? formulacion
            : FormulacionArticulo.SinFormula);
    }

    public async Task<IReadOnlyList<FormulacionArticulo>> ObtenerVariasAsync(IReadOnlyList<ItemSolicitado> items, CancellationToken ct)
    {
        var resultado = new List<FormulacionArticulo>(items.Count);
        foreach (var item in items)
            resultado.Add(await ObtenerAsync(item.IdArticulo, item.Cantidad, ct));
        return resultado;
    }
}

/// <summary>Catálogo del ensamble 1052; <paramref name="reemplazos"/> sustituye o agrega artículos.</summary>
internal sealed class CatalogoArticulosDoble1052(IReadOnlyDictionary<int, ArticuloCatalogo>? reemplazos = null) : ICatalogoArticulos
{
    public Task<IReadOnlyDictionary<int, ArticuloCatalogo>> ObtenerAsync(
        IReadOnlyCollection<int> idsArticulo, CancellationToken ct)
    {
        var resultado = new Dictionary<int, ArticuloCatalogo>();
        foreach (var id in idsArticulo.Distinct())
        {
            if (reemplazos is not null && reemplazos.TryGetValue(id, out var reemplazo))
                resultado[id] = reemplazo;
            else if (EnsamblePos1052.Catalogo.TryGetValue(id, out var articulo))
                resultado[id] = articulo;
        }

        return Task.FromResult<IReadOnlyDictionary<int, ArticuloCatalogo>>(resultado);
    }
}
