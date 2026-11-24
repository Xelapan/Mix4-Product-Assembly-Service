using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.VistaPrevia;
using Shouldly;
using static Domain.Tests.Datos.EnsamblePos1053;

namespace Domain.Tests.Ensamble;

/// <summary>
/// Vista previa del ensamble 1053 (Cafeteria Esperanza, bodega 59): Renglón 1 Tipico × 3 y
/// Renglón 2 Los altos × 2 ya en el ensamble.
/// </summary>
public class ConstructorVistaPreviaTests
{
    private static readonly int[] IdsR3 = [CordonBleu, Arroz, Macedonia, Limonada, PanSinMantequilla];

    /// <summary>Se construye en cada test (no en un campo estático) para que el fallo sea el del constructor.</summary>
    private static ResultadoVistaPrevia Construir()
    {
        var itemsEnsamblePos = Items.Where(i => !IdsR3.Contains(i.IdArticulo)).ToList();

        var ensamblePos = CalculadoraEnsamble.Calcular(
            59, new EntradaCalculo(itemsEnsamblePos, Formulaciones, Catalogo, ExistenciasEsperanza));
        var total = CalculadoraEnsamble.Calcular(59, Entrada());

        return ConstructorVistaPrevia.Construir(ensamblePos, total, IdsR3);
    }

    private static FilaAcumulado Fila(ResultadoVistaPrevia v, int idArticulo, bool gasto = false) =>
        v.Acumulado.Single(f => f.IdArticulo == idArticulo && f.Gasto == gasto);

    private static FilaItem ItemDe(ResultadoVistaPrevia v, int idArticulo) => v.PorItem.Single(i => i.IdArticulo == idArticulo);

    [Fact]
    public void Montos_totales_del_ensamble()
    {
        var v = Construir();

        v.MontoEnsamblePos.Valor.ShouldBe(56.39063m);
        v.MontoRenglon.Valor.ShouldBe(30.81338m);
        v.MontoTotal.Valor.ShouldBe(87.20401m);
        v.NumeroLineas.ShouldBe(23);
        v.Acumulado.Count.ShouldBe(23);
    }

    [Fact]
    public void Pan_Q050_en_ensamble_este_renglon_y_total()
    {
        var pan = Fila(Construir(), PanQ050);

        pan.Nombre.ShouldBe("Pan Q0.50");
        pan.EnEnsamblePos.Valor.ShouldBe(3.00000m);
        pan.EsteRenglon.Valor.ShouldBe(5.00000m);
        pan.Total.Valor.ShouldBe(8.00000m);
        pan.Monto.Valor.ShouldBe(1.62624m);
        pan.Existencia!.Value.Valor.ShouldBe(50.00000m);
        pan.Estado.ShouldBe(EstadoFila.Ok);
        pan.Falta.ShouldBeNull();
    }

    [Fact]
    public void Materia_prima_solo_del_renglon_tiene_cero_en_ensamble()
    {
        var cordon = Fila(Construir(), PrCordonBlue);

        cordon.EnEnsamblePos.Valor.ShouldBe(0.00000m);
        cordon.EsteRenglon.Valor.ShouldBe(2.00000m);
        cordon.Total.Valor.ShouldBe(2.00000m);
        cordon.Monto.Valor.ShouldBe(21.94754m);
    }

    [Fact]
    public void Sandia_sale_en_dos_filas_y_la_existencia_solo_en_la_normal()
    {
        var v = Construir();

        var normal = Fila(v, Sandia);
        var gasto = Fila(v, Sandia, gasto: true);

        normal.Total.Valor.ShouldBe(0.01657m);
        gasto.Total.Valor.ShouldBe(0.01657m);
        normal.Existencia!.Value.Valor.ShouldBe(22.90452m);
        gasto.Existencia.ShouldBeNull();
        v.Acumulado.Count(f => f.IdArticulo == Sandia).ShouldBe(2);
    }

    [Fact]
    public void Unico_faltante_es_frijol_colorado_y_el_resto_esta_ok()
    {
        var v = Construir();

        var frijol = Fila(v, FrijolColorado);
        frijol.Estado.ShouldBe(EstadoFila.Faltante);
        frijol.Falta!.Value.Valor.ShouldBe(3.62525m);
        frijol.Existencia!.Value.Valor.ShouldBe(-3.25025m);

        v.Acumulado.Where(f => f.Estado == EstadoFila.Faltante).ShouldHaveSingleItem()
            .IdArticulo.ShouldBe(FrijolColorado);
        v.Acumulado.Where(f => f.Estado == EstadoFila.Ok).ShouldAllBe(f => f.Falta == null);

        var faltante = v.Faltantes.ShouldHaveSingleItem();
        faltante.IdArticulo.ShouldBe(FrijolColorado);
        faltante.Falta.Valor.ShouldBe(3.62525m);
    }

    [Fact]
    public void Acumulado_ordenado_por_monto_descendente()
    {
        var montos = Construir().Acumulado.Select(f => f.Monto.Valor).ToList();

        montos.First().ShouldBe(21.94754m);   // pr cordon blue
        montos.ShouldBe(montos.OrderByDescending(m => m).ToList());
    }

    [Fact]
    public void Suma_por_item_difiere_en_un_cienmilesimo_del_total_consolidado()
    {
        var v = Construir();

        v.SumaPorItem.Valor.ShouldBe(87.20402m);
        v.MontoTotal.Valor.ShouldBe(87.20401m);
    }

    [Fact]
    public void Por_item_trae_trece_con_formula_y_dos_solo_ingreso()
    {
        var v = Construir();

        v.PorItem.Count.ShouldBe(15);
        v.PorItem.Count(i => !i.SoloIngreso).ShouldBe(13);
        v.PorItem.Where(i => i.SoloIngreso).Select(i => i.IdArticulo)
            .ShouldBe([HuevosRevueltos, PanSinMantequilla], ignoreOrder: true);
    }

    [Fact]
    public void Cafe_Termo_sale_una_vez_con_la_cantidad_sumada_de_R1_y_R2()
    {
        var v = Construir();

        v.PorItem.Count(i => i.IdArticulo == CafeTermo).ShouldBe(1);
        var cafe = ItemDe(v, CafeTermo);
        cafe.Cantidad.Valor.ShouldBe(5.00000m);
        cafe.CostoUnitario.Valor.ShouldBe(1.68123m);
        cafe.EsDelRenglon.ShouldBeFalse();
    }

    [Fact]
    public void Items_sin_formula_son_solo_ingreso_y_sin_insumos()
    {
        var v = Construir();

        foreach (var id in new[] { HuevosRevueltos, PanSinMantequilla })
        {
            var item = ItemDe(v, id);
            item.SoloIngreso.ShouldBeTrue();
            item.Insumos.ShouldBeEmpty();
        }

        ItemDe(v, HuevosRevueltos).EsDelRenglon.ShouldBeFalse();
        ItemDe(v, PanSinMantequilla).EsDelRenglon.ShouldBeTrue();
    }

    [Fact]
    public void Exactamente_los_cinco_items_de_R3_son_del_renglon()
    {
        var v = Construir();

        v.PorItem.Where(i => i.EsDelRenglon).Select(i => i.IdArticulo)
            .ShouldBe([CordonBleu, Arroz, Macedonia, Limonada, PanSinMantequilla], ignoreOrder: true);
    }

    [Fact]
    public void Solo_Frijol_parado_tiene_faltante_por_item()
    {
        var v = Construir();

        v.PorItem.Where(i => i.TieneFaltante).ShouldHaveSingleItem().IdArticulo.ShouldBe(FrijolParado);
        ItemDe(v, FrijolParado).Insumos.ShouldContain(i => i.IdArticulo == FrijolColorado && i.ConFaltante);
    }

    [Fact]
    public void No_es_aplicable_por_el_faltante()
    {
        var v = Construir();

        v.EsAplicable.ShouldBeFalse();
        v.Motivos.ShouldContain("faltan 3.62525 frijol colorado");
    }
}
