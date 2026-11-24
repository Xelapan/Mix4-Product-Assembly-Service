using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

/// <summary>Regla de cuadre: tolerancia 0.00001 por ítem con fórmula.</summary>
public class CuadreTests
{
    [Fact]
    public void EnsamblePos1052_cuadra_con_diferencia_de_un_cienmilesimo()
    {
        var r = CalculadoraEnsamble.Calcular(EnsamblePos1052.Esperanza, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

        var cuadre = r.Cuadre.ShouldNotBeNull();
        cuadre.TotalMateriasPrimas.Valor.ShouldBe(90.27025m);
        cuadre.TotalFormulado.Valor.ShouldBe(90.27024m);
        cuadre.Diferencia.Valor.ShouldBe(0.00001m);
        cuadre.Tolerancia.Valor.ShouldBe(0.00006m);
        cuadre.NumeroItemsFormulados.ShouldBe(6);
        cuadre.Cuadra.ShouldBeTrue();
    }

    [Fact]
    public void EnsamblePos1053_cuadra_con_diferencia_de_tres_cienmilesimos()
    {
        var r = CalculadoraEnsamble.Calcular(59, EnsamblePos1053.Entrada());

        var cuadre = r.Cuadre.ShouldNotBeNull();
        cuadre.TotalMateriasPrimas.Valor.ShouldBe(87.20401m);
        cuadre.TotalFormulado.Valor.ShouldBe(87.20404m);   // cifra derivada de las fórmulas del 1053
        cuadre.Diferencia.Valor.ShouldBe(0.00003m);
        cuadre.Tolerancia.Valor.ShouldBe(0.00013m);
        cuadre.NumeroItemsFormulados.ShouldBe(13);
        cuadre.Cuadra.ShouldBeTrue();
    }

    [Fact]
    public void Verificar_no_cuadra_si_la_diferencia_supera_la_tolerancia()
    {
        // 5 × 1.66668 + 1.66670 = 10.00010 contra 10.00000: diferencia 0.00010 > 6 × 0.00001.
        ItemEnsamblado[] items =
        [
            ItemFormulado(80010, 1.66668m), ItemFormulado(80011, 1.66668m), ItemFormulado(80012, 1.66668m),
            ItemFormulado(80013, 1.66668m), ItemFormulado(80014, 1.66668m), ItemFormulado(80015, 1.66670m),
        ];

        var cuadre = Cuadre.Verificar(new Monto(10.00000m), items);

        cuadre.TotalFormulado.Valor.ShouldBe(10.00010m);
        cuadre.Diferencia.Valor.ShouldBe(0.00010m);
        cuadre.Tolerancia.Valor.ShouldBe(0.00006m);
        cuadre.NumeroItemsFormulados.ShouldBe(6);
        cuadre.Cuadra.ShouldBeFalse();
    }

    [Fact]
    public void Calculadora_marca_no_aplicable_si_el_costo_formulado_no_cuadra()
    {
        // 7 unidades con fórmula de 1.00000: costo unitario 0.14286 → monto 1.00002; MP 1.00000.
        var r = CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(80030, 7)],
            new Dictionary<int, FormulacionArticulo> { [80030] = Formula(Insumo(80031, "insumo", 1.00000m, 1.00000m)) },
            new Dictionary<int, ArticuloCatalogo> { [80030] = Articulo(80030, "Plato") },
            Existencias((80031, 5.00000m))));

        r.Cuadre.ShouldNotBeNull().Cuadra.ShouldBeFalse();
        r.Faltantes.ShouldBeEmpty();
        r.EsAplicable.ShouldBeFalse();
        r.Motivos.ShouldBe(["el costo formulado no cuadra con las materias primas"]);
    }

    [Fact]
    public void Item_sin_formula_no_entra_en_el_total_formulado()
    {
        var r = CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(80040, 1), Item(80042, 2)],
            new Dictionary<int, FormulacionArticulo>
            {
                [80040] = Formula(Insumo(80041, "insumo", 2.00000m, 3.00000m)),
                [80042] = FormulacionArticulo.SinFormula,
            },
            new Dictionary<int, ArticuloCatalogo>
            {
                [80040] = Articulo(80040, "Plato"),
                [80042] = Articulo(80042, "Sin fórmula", costo: 5.00000m),
            },
            Existencias((80041, 5.00000m))));

        r.Items.Single(i => i.IdArticulo == 80042).Monto.Valor.ShouldBe(10.00000m);
        var cuadre = r.Cuadre.ShouldNotBeNull();
        cuadre.TotalMateriasPrimas.Valor.ShouldBe(6.00000m);
        cuadre.TotalFormulado.Valor.ShouldBe(6.00000m);
        cuadre.NumeroItemsFormulados.ShouldBe(1);
        cuadre.Cuadra.ShouldBeTrue();
        r.EsAplicable.ShouldBeTrue();
    }

    private static ItemEnsamblado ItemFormulado(int id, decimal monto) =>
        new(id, $"Ítem {id}", new Cantidad(1m), EstadoItem.ConFormula, 1, new Monto(monto), Monto.Cero,
            new Monto(monto), new Monto(monto), []);
}
