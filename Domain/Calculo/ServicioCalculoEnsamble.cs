using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Puertos;

namespace mix4_product_assembly_service.Domain.Calculo;

/// <summary>
/// Orquesta la lectura de formulaciones, catálogo y existencias y delega el cálculo en
/// <see cref="CalculadoraEnsamble"/>. No escribe nada.
/// </summary>
public sealed class ServicioCalculoEnsamble(
    IFormulaciones formulaciones,
    ICatalogoArticulos catalogo,
    IExistencias existencias,
    IAbastecimientoPanaderia? abastecimientoPanaderia = null)
{
    /// <summary>
    /// Agrupa <paramref name="items"/> y <paramref name="adicionales"/> por artículo, lee las formulaciones
    /// (una por artículo, con la cantidad total, en una sola llamada al puerto), el catálogo de todos los ítems y las existencias de las
    /// materias primas, y calcula.
    /// </summary>
    /// <exception cref="ReglaNegocioException">La lista queda vacía o algún artículo no está en el catálogo.</exception>
    public async Task<ResultadoCalculo> CalcularAsync(
        int idBodega,
        IEnumerable<ItemSolicitado> items,
        IEnumerable<ItemSolicitado>? adicionales = null,
        CancellationToken ct = default)
    {
        var agrupados = Agrupar(adicionales is null ? items : items.Concat(adicionales));

        if (agrupados.Count == 0)
            throw new ReglaNegocioException("Debe indicar al menos un ítem para calcular.");

        var lectura = await LeerAsync(idBodega, [agrupados], ct);

        return CalculadoraEnsamble.Calcular(idBodega,
            new EntradaCalculo(agrupados, lectura.Formulaciones[0], lectura.Catalogo, lectura.Existencias,
                lectura.IdPanaderiaHermana, lectura.ArticulosCubiertos));
    }

    /// <summary>
    /// Calcula a la vez el ensamble POS (<paramref name="itemsEnsamblePos"/>) y el ensamble POS más el renglón en captura
    /// (la unión de ambos conjuntos). Una sola llamada de formulaciones con cada (artículo, cantidad) distinto; catálogo y
    /// existencias una vez para la unión. Un conjunto vacío produce un resultado vacío, sin la excepción de <see cref="CalcularAsync"/>.
    /// </summary>
    /// <exception cref="ReglaNegocioException">Algún artículo no está en el catálogo.</exception>
    public async Task<(ResultadoCalculo EnsamblePos, ResultadoCalculo Total)> CalcularVistaPreviaAsync(
        int idBodega,
        IEnumerable<ItemSolicitado> itemsEnsamblePos,
        IEnumerable<ItemSolicitado> itemsRenglon,
        CancellationToken ct = default)
    {
        var enEnsamblePos = itemsEnsamblePos.ToList();
        var ensamblePos = Agrupar(enEnsamblePos);
        var total = Agrupar(enEnsamblePos.Concat(itemsRenglon));

        var lectura = await LeerAsync(idBodega, [ensamblePos, total], ct);

        return (
            CalculadoraEnsamble.Calcular(idBodega,
                new EntradaCalculo(ensamblePos, lectura.Formulaciones[0], lectura.Catalogo, lectura.Existencias,
                    lectura.IdPanaderiaHermana, lectura.ArticulosCubiertos)),
            CalculadoraEnsamble.Calcular(idBodega,
                new EntradaCalculo(total, lectura.Formulaciones[1], lectura.Catalogo, lectura.Existencias,
                    lectura.IdPanaderiaHermana, lectura.ArticulosCubiertos)));
    }

    /// <summary>
    /// Calcula el costo total estimado por ensamble en lote sin consultar existencias (una lectura de formulaciones y una de
    /// catálogo para todos). Un ensamble sin ítems o con algún artículo ausente en catálogo devuelve <c>null</c>.
    /// </summary>
    public async Task<IReadOnlyDictionary<int, decimal?>> CalcularCostosAsync(
        IReadOnlyList<(int IdEnsamblePos, int IdBodega, IReadOnlyList<ItemSolicitado> Items)> ensambles,
        CancellationToken ct = default)
    {
        if (ensambles.Count == 0)
            return new Dictionary<int, decimal?>();

        var agrupadosPorId = ensambles
            .Select(e => (e.IdEnsamblePos, e.IdBodega, Items: Agrupar(e.Items)))
            .ToList();

        var pares = agrupadosPorId
            .SelectMany(e => e.Items)
            .Distinct()
            .ToList();

        var cacheForm = pares.Count == 0
            ? new Dictionary<ItemSolicitado, FormulacionArticulo>()
            : pares.Zip(await formulaciones.ObtenerVariasAsync(pares, ct)).ToDictionary(p => p.First, p => p.Second);

        var idsItems = pares.Select(p => p.IdArticulo).Distinct().ToList();
        var catalogoPorArticulo = idsItems.Count == 0
            ? new Dictionary<int, ArticuloCatalogo>()
            : await catalogo.ObtenerAsync(idsItems, ct);

        IReadOnlyDictionary<int, Cantidad> sinExistencias = new Dictionary<int, Cantidad>();
        var resultado = new Dictionary<int, decimal?>(agrupadosPorId.Count);

        foreach (var (idEnsamblePos, idBodega, items) in agrupadosPorId)
        {
            if (items.Count == 0 || items.Any(i => !catalogoPorArticulo.ContainsKey(i.IdArticulo)))
            {
                resultado[idEnsamblePos] = null;
                continue;
            }

            var formPorArt = items.ToDictionary(i => i.IdArticulo, i => cacheForm[i]);
            resultado[idEnsamblePos] = CalculadoraEnsamble.Calcular(
                idBodega,
                new EntradaCalculo(items, formPorArt, catalogoPorArticulo, sinExistencias)).TotalItems.Valor;
        }

        return resultado;
    }

    /// <summary>Datos leídos para uno o más conjuntos de ítems: formulaciones por conjunto, catálogo y existencias.</summary>
    private sealed record Lectura(
        IReadOnlyList<IReadOnlyDictionary<int, FormulacionArticulo>> Formulaciones,
        IReadOnlyDictionary<int, ArticuloCatalogo> Catalogo,
        IReadOnlyDictionary<int, Cantidad> Existencias,
        int? IdPanaderiaHermana = null,
        IReadOnlySet<int>? ArticulosCubiertos = null);

    // Los conjuntos comparten ítems: cada par (artículo, cantidad) se pide una sola vez, en una única llamada al puerto.
    private async Task<Lectura> LeerAsync(
        int idBodega, IReadOnlyList<IReadOnlyList<ItemSolicitado>> conjuntos, CancellationToken ct)
    {
        var idsItems = conjuntos.SelectMany(c => c).Select(i => i.IdArticulo).Distinct().ToList();
        if (idsItems.Count == 0)
            return new Lectura(
                conjuntos.Select(_ => (IReadOnlyDictionary<int, FormulacionArticulo>)new Dictionary<int, FormulacionArticulo>()).ToList(),
                new Dictionary<int, ArticuloCatalogo>(),
                new Dictionary<int, Cantidad>());

        var pares = conjuntos.SelectMany(c => c).Distinct().ToList();
        var leidas = await formulaciones.ObtenerVariasAsync(pares, ct);
        var cache = pares.Zip(leidas).ToDictionary(p => p.First, p => p.Second);

        var formulacionesPorConjunto = conjuntos
            .Select(conjunto => (IReadOnlyDictionary<int, FormulacionArticulo>)
                conjunto.ToDictionary(item => item.IdArticulo, item => cache[item]))
            .ToList();

        var catalogoPorArticulo = await catalogo.ObtenerAsync(idsItems, ct);
        var ausente = idsItems.Cast<int?>().FirstOrDefault(id => !catalogoPorArticulo.ContainsKey(id!.Value));
        if (ausente is not null)
            throw new ReglaNegocioException($"El artículo {ausente} no existe en el catálogo.");

        var idsMateriasPrimas = IdsMateriasPrimas(cache.Values);
        var existenciasPorArticulo = await existencias.ObtenerAsync(idBodega, idsMateriasPrimas, ct);

        int? idPanaderiaHermana = null;
        IReadOnlySet<int>? articulosCubiertos = null;
        if (abastecimientoPanaderia is not null && idsMateriasPrimas.Count > 0)
        {
            idPanaderiaHermana = await abastecimientoPanaderia.ObtenerPanaderiaHermanaAsync(idBodega, ct);
            if (idPanaderiaHermana is not null)
                articulosCubiertos = await abastecimientoPanaderia.ObtenerArticulosCubiertosAsync(idsMateriasPrimas, ct);
        }

        return new Lectura(formulacionesPorConjunto, catalogoPorArticulo, existenciasPorArticulo,
            idPanaderiaHermana, articulosCubiertos);
    }

    private static List<ItemSolicitado> Agrupar(IEnumerable<ItemSolicitado> items) =>
        items.GroupBy(i => i.IdArticulo)
             .Select(g => new ItemSolicitado(g.Key, g.Aggregate(Cantidad.Cero, (suma, i) => suma + i.Cantidad)))
             .ToList();

    /// <summary>
    /// Ids de las materias primas cuya existencia se consulta, con la misma regla que la calculadora:
    /// fórmulas con <c>FormulasAutorizadas == 1</c>, insumos con control de existencias y cantidad distinta de 0.
    /// </summary>
    private static List<int> IdsMateriasPrimas(IEnumerable<FormulacionArticulo> formulaciones) =>
        formulaciones
            .Where(f => f.FormulasAutorizadas == 1)
            .SelectMany(f => f.Insumos)
            .Where(i => i.ControlExistencias == true && i.Cantidad.Valor != 0)
            .Select(i => i.IdArticulo)
            .Distinct()
            .ToList();
}
