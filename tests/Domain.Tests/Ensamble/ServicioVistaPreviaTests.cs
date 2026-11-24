using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Puertos;
using NSubstitute;
using Shouldly;
using static Domain.Tests.Datos.EnsamblePos1053;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

/// <summary>
/// <see cref="ServicioCalculoEnsamble.CalcularVistaPreviaAsync"/> con los puertos alimentados por el ensamble 1053
/// (Cafeteria Esperanza, bodega 59): Renglón 1 Tipico × 3 y Renglón 2 Los altos × 2 como ensamble.
/// </summary>
public class ServicioVistaPreviaTests
{
    private const int Esperanza = 59;
    private static readonly int[] IdsR3 = [CordonBleu, Arroz, Macedonia, Limonada, PanSinMantequilla];

    private static readonly IReadOnlyList<ItemSolicitado> ItemsEnsamblePos =
        Items.Where(i => !IdsR3.Contains(i.IdArticulo)).ToList();

    private static readonly IReadOnlyList<ItemSolicitado> ItemsRenglon =
        Items.Where(i => IdsR3.Contains(i.IdArticulo)).ToList();

    private readonly IFormulaciones _formulaciones = Substitute.For<IFormulaciones>();
    private readonly ICatalogoArticulos _catalogo = Substitute.For<ICatalogoArticulos>();
    private readonly IExistencias _existencias = Substitute.For<IExistencias>();
    private readonly ServicioCalculoEnsamble _servicio;

    public ServicioVistaPreviaTests()
    {
        _formulaciones.ObtenerVariasAsync(Arg.Any<IReadOnlyList<ItemSolicitado>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyList<FormulacionArticulo>>(
                ci.Arg<IReadOnlyList<ItemSolicitado>>().Select(i => Formulaciones[i.IdArticulo]).ToList()));
        _catalogo.ObtenerAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyDictionary<int, ArticuloCatalogo>>(
                Catalogo
                    .Where(c => ci.Arg<IReadOnlyCollection<int>>().Contains(c.Key))
                    .ToDictionary(c => c.Key, c => c.Value)));
        _existencias.ObtenerAsync(Arg.Any<int>(), Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(ExistenciasEsperanza));
        _servicio = new ServicioCalculoEnsamble(_formulaciones, _catalogo, _existencias);
    }

    [Fact]
    public async Task Devuelve_ensamble_y_total_con_las_cifras_del_1053()
    {
        var (ensamblePos, total) = await _servicio.CalcularVistaPreviaAsync(Esperanza, ItemsEnsamblePos, ItemsRenglon);

        ensamblePos.TotalMateriasPrimas.Valor.ShouldBe(56.39063m);
        total.TotalMateriasPrimas.Valor.ShouldBe(87.20401m);
        ensamblePos.IdBodega.ShouldBe(Esperanza);
        total.IdBodega.ShouldBe(Esperanza);
    }

    [Fact]
    public async Task Lee_las_formulaciones_en_una_sola_llamada_con_cada_par_articulo_cantidad_distinto_una_vez()
    {
        await _servicio.CalcularVistaPreviaAsync(Esperanza, ItemsEnsamblePos, ItemsRenglon);

        // 10 artículos del ensamble + 5 del renglón; el total repite los 10 con la misma cantidad (caché).
        await _formulaciones.Received(1).ObtenerVariasAsync(
            Arg.Is<IReadOnlyList<ItemSolicitado>>(l =>
                l.Count == 15
                && l.Contains(Item(CafeTermo, 5.00000m))
                && l.Contains(Item(Tipico, 3.00000m))
                && l.Contains(Item(CordonBleu, 2.00000m))),
            Arg.Any<CancellationToken>());
        await _formulaciones.DidNotReceive().ObtenerAsync(Arg.Any<int>(), Arg.Any<Cantidad>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Un_articulo_en_ambos_conjuntos_con_cantidades_distintas_se_lee_una_vez_por_cantidad()
    {
        // Arroz × 2 en el ensamble y × 2 en el renglón: el total lo pide con 4.
        await _servicio.CalcularVistaPreviaAsync(Esperanza, [Item(Arroz, 2m)], [Item(Arroz, 2m)]);

        await _formulaciones.Received(1).ObtenerVariasAsync(
            Arg.Is<IReadOnlyList<ItemSolicitado>>(l =>
                l.Count == 2 && l.Contains(Item(Arroz, 2.00000m)) && l.Contains(Item(Arroz, 4.00000m))),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consulta_catalogo_y_existencias_una_sola_vez_para_la_union()
    {
        await _servicio.CalcularVistaPreviaAsync(Esperanza, ItemsEnsamblePos, ItemsRenglon);

        var idsItems = Items.Select(i => i.IdArticulo).Distinct().ToHashSet();
        idsItems.Count.ShouldBe(15);
        await _catalogo.Received(1).ObtenerAsync(
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 15 && ids.ToHashSet().SetEquals(idsItems)),
            Arg.Any<CancellationToken>());

        // Materias primas con cantidad distinta de 0 de ambos conjuntos (Ajo y pr sandia decoracion van en 0).
        var idsMp = ExistenciasEsperanza.Keys.ToHashSet();
        idsMp.Count.ShouldBe(22);
        await _existencias.Received(1).ObtenerAsync(
            Esperanza,
            Arg.Is<IReadOnlyCollection<int>>(ids => ids.Count == 22 && ids.ToHashSet().SetEquals(idsMp)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Ensamble_vacio_deja_el_ensamble_en_cero_y_el_total_igual_al_calculo_del_renglon_solo()
    {
        var soloRenglon = CalculadoraEnsamble.Calcular(
            Esperanza, new EntradaCalculo(ItemsRenglon, Formulaciones, Catalogo, ExistenciasEsperanza));

        var (ensamblePos, total) = await _servicio.CalcularVistaPreviaAsync(Esperanza, [], ItemsRenglon);

        ensamblePos.Items.Count.ShouldBe(0);
        ensamblePos.MateriasPrimas.Count.ShouldBe(0);
        ensamblePos.TotalMateriasPrimas.Valor.ShouldBe(0m);
        total.Items.Count.ShouldBe(soloRenglon.Items.Count);
        total.MateriasPrimas.Count.ShouldBe(soloRenglon.MateriasPrimas.Count);
        total.TotalMateriasPrimas.ShouldBe(soloRenglon.TotalMateriasPrimas);
        total.TotalMateriasPrimas.Valor.ShouldBeGreaterThan(0m);
    }

    [Fact]
    public async Task Ambos_conjuntos_vacios_devuelven_dos_resultados_vacios_sin_lanzar()
    {
        var (ensamblePos, total) = await _servicio.CalcularVistaPreviaAsync(Esperanza, [], []);

        foreach (var resultado in new[] { ensamblePos, total })
        {
            resultado.Items.Count.ShouldBe(0);
            resultado.MateriasPrimas.Count.ShouldBe(0);
            resultado.Faltantes.Count.ShouldBe(0);
            resultado.TotalMateriasPrimas.Valor.ShouldBe(0m);
        }
    }

    [Fact]
    public async Task Articulo_ausente_del_catalogo_lanza_ReglaNegocioException_como_CalcularAsync()
    {
        const int ausente = 80300;
        _formulaciones.ObtenerVariasAsync(Arg.Any<IReadOnlyList<ItemSolicitado>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult<IReadOnlyList<FormulacionArticulo>>(
                ci.Arg<IReadOnlyList<ItemSolicitado>>()
                    .Select(i => i.IdArticulo == ausente ? FormulacionArticulo.SinFormula : Formulaciones[i.IdArticulo])
                    .ToList()));

        await Should.ThrowAsync<ReglaNegocioException>(() =>
            _servicio.CalcularVistaPreviaAsync(Esperanza, ItemsEnsamblePos, [.. ItemsRenglon, Item(ausente, 1m)]));
        await Should.ThrowAsync<ReglaNegocioException>(() =>
            _servicio.CalcularVistaPreviaAsync(Esperanza, [.. ItemsEnsamblePos, Item(ausente, 1m)], ItemsRenglon));
    }
}
