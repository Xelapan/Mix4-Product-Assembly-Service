using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Puertos;
using NSubstitute;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

public class ServicioCalculoEnsambleTests
{
    private static readonly int[] IdsMateriasPrimas1052 =
        [19690, 460, 25461, 18130, 14492, 6374, 451, 1855, 1852, 620, 635, 2106, 412, 407];

    private readonly IFormulaciones _formulaciones = Substitute.For<IFormulaciones>();
    private readonly ICatalogoArticulos _catalogo = Substitute.For<ICatalogoArticulos>();
    private readonly IExistencias _existencias = Substitute.For<IExistencias>();
    private readonly ServicioCalculoEnsamble _servicio;

    public ServicioCalculoEnsambleTests()
    {
        // Puertos alimentados con las cifras del ensamble 1052 (Cafetería Esperanza).
        _formulaciones.ObtenerVariasAsync(Arg.Any<IReadOnlyList<ItemSolicitado>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyList<FormulacionArticulo>>(
                ci.Arg<IReadOnlyList<ItemSolicitado>>().Select(i => EnsamblePos1052.Formulaciones[i.IdArticulo]).ToList()));
        _catalogo.ObtenerAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyDictionary<int, ArticuloCatalogo>>(
                EnsamblePos1052.Catalogo
                    .Where(c => ci.Arg<IReadOnlyCollection<int>>().Contains(c.Key))
                    .ToDictionary(c => c.Key, c => c.Value)));
        _existencias.ObtenerAsync(Arg.Any<int>(), Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(EnsamblePos1052.ExistenciasEsperanza));
        _servicio = new ServicioCalculoEnsamble(_formulaciones, _catalogo, _existencias);
    }

    [Fact]
    public async Task Lee_las_formulaciones_en_una_sola_llamada_con_un_par_por_articulo_y_la_cantidad_total()
    {
        await _servicio.CalcularAsync(EnsamblePos1052.Esperanza, EnsamblePos1052.Items);

        // 14 ítems sin agrupar → 10 artículos en una única llamada.
        await _formulaciones.Received(1).ObtenerVariasAsync(
            Arg.Is<IReadOnlyList<ItemSolicitado>>(l =>
                l.Count == 10
                && l.Contains(Item(EnsamblePos1052.Pollo, 6.00000m))
                && l.Contains(Item(EnsamblePos1052.Chuleta, 2.00000m))
                && l.Contains(Item(EnsamblePos1052.PorcionEnsalada, 6.00000m))
                && l.Contains(Item(EnsamblePos1052.PanConAjo, 6.00000m))),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task No_lee_las_formulaciones_articulo_por_articulo()
    {
        await _servicio.CalcularAsync(EnsamblePos1052.Esperanza, EnsamblePos1052.Items);

        await _formulaciones.DidNotReceive().ObtenerAsync(Arg.Any<int>(), Arg.Any<Cantidad>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Los_adicionales_se_suman_al_articulo()
    {
        var adicionales = new[] { Item(EnsamblePos1052.Pollo, 1.5m) };

        await _servicio.CalcularAsync(EnsamblePos1052.Esperanza, EnsamblePos1052.Items, adicionales);

        await _formulaciones.Received(1).ObtenerVariasAsync(
            Arg.Is<IReadOnlyList<ItemSolicitado>>(l => l.Contains(Item(EnsamblePos1052.Pollo, 7.50000m))),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consulta_el_catalogo_de_los_10_items_y_las_existencias_de_las_14_materias_primas()
    {
        await _servicio.CalcularAsync(EnsamblePos1052.Esperanza, EnsamblePos1052.Items);

        var idsItems = EnsamblePos1052.Items.Select(i => i.IdArticulo).Distinct().ToHashSet();
        idsItems.Count.ShouldBe(10);
        await _catalogo.Received(1).ObtenerAsync(
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 10 && ids.ToHashSet().SetEquals(idsItems)),
            Arg.Any<CancellationToken>());

        var idsMp = IdsMateriasPrimas1052.ToHashSet();
        await _existencias.Received(1).ObtenerAsync(
            EnsamblePos1052.Esperanza,
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 14 && ids.ToHashSet().SetEquals(idsMp)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Lista_vacia_lanza_ReglaNegocioException()
    {
        await Should.ThrowAsync<ReglaNegocioException>(() =>
            _servicio.CalcularAsync(EnsamblePos1052.Esperanza, []));
    }

    [Fact]
    public async Task Cantidad_menor_o_igual_a_cero_lanza_ReglaNegocioException()
    {
        await Should.ThrowAsync<ReglaNegocioException>(() =>
            _servicio.CalcularAsync(EnsamblePos1052.Esperanza, [Item(EnsamblePos1052.Pollo, 0m)]));
        await Should.ThrowAsync<ReglaNegocioException>(() =>
            _servicio.CalcularAsync(EnsamblePos1052.Esperanza, [Item(EnsamblePos1052.Pollo, -1m)]));
    }

    [Fact]
    public async Task Articulo_ausente_del_catalogo_lanza_ReglaNegocioException()
    {
        const int ausente = 80300;
        _formulaciones.ObtenerVariasAsync(Arg.Any<IReadOnlyList<ItemSolicitado>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyList<FormulacionArticulo>>(
                ci.Arg<IReadOnlyList<ItemSolicitado>>()
                    .Select(i => i.IdArticulo == ausente ? FormulacionArticulo.SinFormula : EnsamblePos1052.Formulaciones[i.IdArticulo])
                    .ToList()));

        await Should.ThrowAsync<ReglaNegocioException>(() =>
            _servicio.CalcularAsync(EnsamblePos1052.Esperanza, [.. EnsamblePos1052.Items, Item(ausente, 1m)]));
    }

    [Fact]
    public async Task EnsamblePos1052_en_Esperanza_suma_90_27025_y_es_aplicable()
    {
        var r = await _servicio.CalcularAsync(EnsamblePos1052.Esperanza, EnsamblePos1052.Items);

        r.IdBodega.ShouldBe(EnsamblePos1052.Esperanza);
        r.TotalMateriasPrimas.Valor.ShouldBe(90.27025m);
        r.MateriasPrimas.Count.ShouldBe(14);
        r.EsAplicable.ShouldBeTrue();
    }
}
