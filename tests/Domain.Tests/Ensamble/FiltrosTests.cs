using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

/// <summary>Filtros de insumos del cálculo: líneas en 0 y sin control de existencias.</summary>
public class FiltrosTests
{
    private const int Plato = 80010, Insumo1 = 80011, Insumo2 = 80012;

    private static ResultadoCalculo Calcular(FormulacionArticulo formulacion, decimal costoCatalogo = 0m, decimal precio = 0m) =>
        CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(Plato, 2)],
            new Dictionary<int, FormulacionArticulo> { [Plato] = formulacion },
            new Dictionary<int, ArticuloCatalogo> { [Plato] = Articulo(Plato, "Plato", costoCatalogo, precio) },
            new Dictionary<int, Cantidad>()));

    [Fact]
    public void Linea_en_cero_se_omite()
    {
        var r = Calcular(Formula(Insumo(Insumo1, "uno", 1.00000m, 2.00000m), Insumo(Insumo2, "cero", 0.000004m, 5.00000m)));

        r.Items.Single().Insumos.Select(i => i.IdArticulo).ShouldBe([Insumo1]);
        r.MateriasPrimas.Select(m => m.Clave.IdArticulo).ShouldBe([Insumo1]);
    }

    [Fact]
    public void Todas_las_lineas_omitidas_deja_el_item_sin_formula_a_catalogo()
    {
        var r = Calcular(
            Formula(Insumo(Insumo1, "agua", 1.00000m, 2.00000m, control: false), Insumo(Insumo2, "cero", 0m, 5m)),
            costoCatalogo: 3.00000m, precio: 7.00000m);

        var item = r.Items.Single();
        item.Estado.ShouldBe(EstadoItem.SinFormula);
        item.CostoUnitario.Valor.ShouldBe(3.00000m);
        item.Precio.Valor.ShouldBe(7.00000m);
        item.Monto.Valor.ShouldBe(6.00000m);
        item.Insumos.ShouldBeEmpty();
        r.MateriasPrimas.ShouldBeEmpty();
    }
}
