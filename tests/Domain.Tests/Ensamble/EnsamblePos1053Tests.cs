using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.EnsamblePos1053;

namespace Domain.Tests.Ensamble;

/// <summary>ensamble 1053, Cafeteria Esperanza.</summary>
public class EnsamblePos1053Tests
{
    private static readonly ResultadoCalculo R = CalculadoraEnsamble.Calcular(59, Entrada());

    private static ItemEnsamblado ItemDe(int id) => R.Items.Single(i => i.IdArticulo == id);

    [Fact]
    public void Trece_items_con_formula_y_dos_sin()
    {
        R.Items.Count(i => i.Estado == EstadoItem.ConFormula).ShouldBe(13);
        R.Items.Where(i => i.Estado == EstadoItem.SinFormula).Select(i => i.IdArticulo)
            .ShouldBe([HuevosRevueltos, PanSinMantequilla], ignoreOrder: true);
    }

    [Fact]
    public void Costos_unitarios_del_ensamble()
    {
        ItemDe(CafeTermo).Cantidad.Valor.ShouldBe(5.00000m);
        ItemDe(CafeTermo).CostoUnitario.Valor.ShouldBe(1.68123m);
        ItemDe(CordonBleu).CostoUnitario.Valor.ShouldBe(11.75855m);
        ItemDe(Tipico).CostoUnitario.Valor.ShouldBe(6.87978m);
    }

    [Fact]
    public void Veintitres_lineas_con_sandia_normal_y_gasto()
    {
        R.MateriasPrimas.Count.ShouldBe(23);
        R.MateriasPrimas.ShouldContain(m => m.Clave == new ClaveMateriaPrima(Sandia, false));
        R.MateriasPrimas.ShouldContain(m => m.Clave == new ClaveMateriaPrima(Sandia, true));
        R.TotalMateriasPrimas.Valor.ShouldBe(87.20401m);
    }

    [Fact]
    public void Unico_faltante_frijol_colorado()
    {
        var faltante = R.Faltantes.ShouldHaveSingleItem();
        faltante.IdArticulo.ShouldBe(FrijolColorado);
        faltante.Requerido.Valor.ShouldBe(0.37500m);
        faltante.Existencia.Valor.ShouldBe(-3.25025m);
        faltante.Falta.Valor.ShouldBe(3.62525m);
        R.EsAplicable.ShouldBeFalse();
    }
}
