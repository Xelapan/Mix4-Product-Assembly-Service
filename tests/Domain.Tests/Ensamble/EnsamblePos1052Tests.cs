using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.EnsamblePos1052;

namespace Domain.Tests.Ensamble;

/// <summary>ensamble 1052, Cafeteria Esperanza.</summary>
public class EnsamblePos1052Tests
{
    private static readonly ResultadoCalculo R = CalculadoraEnsamble.Calcular(Esperanza, Entrada(ExistenciasEsperanza));

    private static ItemEnsamblado ItemDe(int id) => R.Items.Single(i => i.IdArticulo == id);
    private static LineaMateriaPrima Mp(int id) => R.MateriasPrimas.Single(m => m.Clave == new ClaveMateriaPrima(id, false));

    [Fact]
    public void Diez_items_sumados_por_articulo_seis_con_formula_y_cuatro_sin()
    {
        R.Items.Count.ShouldBe(10);
        R.Items.Count(i => i.Estado == EstadoItem.ConFormula).ShouldBe(6);
        R.Items.Count(i => i.Estado == EstadoItem.SinFormula).ShouldBe(4);

        ItemDe(Pollo).Cantidad.Valor.ShouldBe(6.00000m);
        ItemDe(Chuleta).Cantidad.Valor.ShouldBe(2.00000m);
        ItemDe(PorcionEnsalada).Cantidad.Valor.ShouldBe(6.00000m);
        ItemDe(Arroz).Cantidad.Valor.ShouldBe(2.00000m);
        ItemDe(Limonada).Cantidad.Valor.ShouldBe(6.00000m);
        ItemDe(PanConAjo).Cantidad.Valor.ShouldBe(6.00000m);
        foreach (var id in new[] { JugoPapaya, PanSinMantequilla, EnsaladaMixta, PanConMantequilla })
        {
            ItemDe(id).Cantidad.Valor.ShouldBe(2.00000m);
            ItemDe(id).Estado.ShouldBe(EstadoItem.SinFormula);
        }
    }

    [Theory]
    [InlineData(Pollo, "55.17289", "9.19548", "55.17288")]
    [InlineData(Chuleta, "17.98781", "8.99391", "17.98782")]
    [InlineData(Limonada, "10.58820", "1.76470", "10.58820")]
    [InlineData(PorcionEnsalada, "3.19710", "0.53285", "3.19710")]
    [InlineData(PanConAjo, "2.43936", "0.40656", "2.43936")]
    [InlineData(Arroz, "0.88488", "0.44244", "0.88488")]
    public void Costos_formulados_del_ensamble(int id, string suma, string unitario, string monto)
    {
        var item = ItemDe(id);
        item.SumaInsumos.Valor.ShouldBe(D(suma));
        item.CostoUnitario.Valor.ShouldBe(D(unitario));
        item.Monto.Valor.ShouldBe(D(monto));
    }

    [Fact]
    public void Items_sin_formula_a_costo_de_catalogo_sin_insumos()
    {
        foreach (var id in new[] { JugoPapaya, PanSinMantequilla, EnsaladaMixta, PanConMantequilla })
        {
            ItemDe(id).CostoUnitario.Valor.ShouldBe(0.00000m);
            ItemDe(id).Insumos.ShouldBeEmpty();
        }
    }

    [Fact]
    public void Precio_de_todo_item_es_el_de_catalogo()
    {
        // Ensamble (detalle del ingreso 22).
        ItemDe(Pollo).Precio.Valor.ShouldBe(39.00000m);
        ItemDe(Chuleta).Precio.Valor.ShouldBe(39.00000m);
        ItemDe(PorcionEnsalada).Precio.Valor.ShouldBe(13.00000m);
        ItemDe(Arroz).Precio.Valor.ShouldBe(5.00000m);
        ItemDe(PanConAjo).Precio.Valor.ShouldBe(0.00000m);
        foreach (var id in new[] { JugoPapaya, PanSinMantequilla, EnsaladaMixta, PanConMantequilla })
            ItemDe(id).Precio.Valor.ShouldBe(0.00000m);

        ItemDe(Limonada).Precio.Valor.ShouldBe(3.00000m);
    }

    [Fact]
    public void Precio_de_materias_primas_es_el_de_catalogo()
    {
        // Ensamble (detalle del egreso 23): solo tocino, Pan Q0.50, cebolla y arroz tienen precio.
        Mp(Tocino).Precio.Valor.ShouldBe(19.00000m);
        Mp(PanQ050).Precio.Valor.ShouldBe(0.50000m);
        Mp(Cebolla).Precio.Valor.ShouldBe(3.50000m);
        Mp(ArrozPrecocido).Precio.Valor.ShouldBe(5.00000m);
        R.MateriasPrimas.Where(m => m.Clave.IdArticulo is not (Tocino or PanQ050 or Cebolla or ArrozPrecocido))
            .ShouldAllBe(m => m.Precio.Valor == 0.00000m);
    }

    [Theory]
    [InlineData(Pechuga, "1.21860", "29.67535")]
    [InlineData(Tocino, "0.37500", "12.05389")]
    [InlineData(ChuletaAhumada, "0.43750", "11.71866")]
    [InlineData(EsenciaLimon, "1.64250", "10.58820")]
    [InlineData(Lechuga, "0.41875", "8.59976")]
    [InlineData(PanQ050, "24.00000", "4.87872")]
    [InlineData(Tomate, "0.61250", "3.86844")]
    [InlineData(Aderezo, "0.33643", "1.80805")]
    [InlineData(Relleno, "0.06250", "1.78234")]
    [InlineData(Cebolla, "0.14000", "1.47377")]
    [InlineData(Aceite, "0.02364", "1.05116")]
    [InlineData(Zanahoria, "0.17500", "1.01318")]
    [InlineData(ArrozPrecocido, "0.18420", "0.88488")]
    [InlineData(SalsaVino, "0.31250", "0.87385")]
    public void Materias_primas_consolidadas_del_ensamble(int id, string cantidad, string monto)
    {
        Mp(id).Cantidad.Valor.ShouldBe(D(cantidad));
        Mp(id).Monto.Valor.ShouldBe(D(monto));
    }

    [Fact]
    public void Catorce_materias_primas_ordenadas_por_monto_y_totales()
    {
        R.MateriasPrimas.Count.ShouldBe(14);
        R.MateriasPrimas.ShouldAllBe(m => !m.Clave.Gasto);
        R.MateriasPrimas.Select(m => m.Monto.Valor).ShouldBeInOrder(SortDirection.Descending);
        R.TotalMateriasPrimas.Valor.ShouldBe(90.27025m);
        R.TotalItems.Valor.ShouldBe(90.27024m);
    }

    [Fact]
    public void Aceite_de_la_chuleta_redondeado()
    {
        var aceite = ItemDe(Chuleta).Insumos.Single(i => i.IdArticulo == Aceite);
        aceite.Cantidad.Valor.ShouldBe(0.00498m);   // ensamble 1052: 0.004976 → 0.00498
        aceite.Monto.Valor.ShouldBe(0.22144m);      // derivado: A5(0.00498 × 44.46531)
    }

    [Fact]
    public void Omite_insumos_sin_control_de_existencias()
    {
        R.Items.SelectMany(i => i.Insumos).ShouldNotContain(i => i.IdArticulo == 80001 || i.IdArticulo == 1578);
        R.MateriasPrimas.ShouldNotContain(m => m.Clave.IdArticulo == 80001 || m.Clave.IdArticulo == 1578);
    }

    private static decimal D(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
}
