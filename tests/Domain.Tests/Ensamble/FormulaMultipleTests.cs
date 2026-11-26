using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

/// <summary>
/// Errores de configuración. MIXJulio no tiene artículos con más de una fórmula, por eso los datos son
/// sintéticos sobre la entrada del 1052.
/// </summary>
public class FormulaMultipleTests
{
    [Fact]
    public void Articulo_con_dos_formulas_autorizadas_es_error_de_configuracion()
    {
        var r = CalcularSobre1052(
            Item(80100, 2),
            80100, new FormulacionArticulo(2, []), Articulo(80100, "Plato duplicado", precio: 25.00000m));

        var item = r.Items.Single(i => i.IdArticulo == 80100);
        item.Estado.ShouldBe(EstadoItem.ErrorConfiguracion);
        item.FormulasAutorizadas.ShouldBe(2);
        item.Insumos.ShouldBeEmpty();
        item.CostoUnitario.Valor.ShouldBe(0.00000m);
        item.SumaInsumos.Valor.ShouldBe(0.00000m);
        item.Monto.Valor.ShouldBe(0.00000m);
        item.Precio.Valor.ShouldBe(25.00000m);

        SinCambiosEnMateriasPrimas(r);
        r.EsAplicable.ShouldBeFalse();
        r.Motivos.ShouldBe(["el artículo Plato duplicado tiene 2 fórmulas autorizadas"]);
    }

    [Fact]
    public void Insumo_con_cantidad_y_sin_tipo_de_articulo_es_error_de_configuracion()
    {
        var r = CalcularSobre1052(
            Item(80200, 1),
            80200, Formula(Insumo(80201, "Insumo sin tipo", 1.00000m, 9.00000m, control: null)),
            Articulo(80200, "Plato sin tipo", precio: 12.00000m));

        var item = r.Items.Single(i => i.IdArticulo == 80200);
        item.Estado.ShouldBe(EstadoItem.ErrorConfiguracion);
        item.Insumos.ShouldBeEmpty();
        item.CostoUnitario.Valor.ShouldBe(0.00000m);
        item.Monto.Valor.ShouldBe(0.00000m);
        item.Precio.Valor.ShouldBe(12.00000m);

        SinCambiosEnMateriasPrimas(r);
        r.EsAplicable.ShouldBeFalse();
        r.Motivos.ShouldBe(["el artículo Plato sin tipo tiene el insumo Insumo sin tipo sin tipo de artículo"]);
    }

    [Fact]
    public void Linea_sin_tipo_con_cantidad_cero_no_provoca_error()
    {
        var r = CalcularSobre1052(
            Item(80300, 1),
            80300, Formula(Insumo(80301, "Insumo sin tipo", 0.00000m, 9.00000m, control: null),
                           Insumo(EnsamblePos1052.Tomate, "tomate rojo", 1.00000m, 6.31582m)),
            Articulo(80300, "Plato con línea muerta"));

        r.Items.Single(i => i.IdArticulo == 80300).Estado.ShouldBe(EstadoItem.ConFormula);
        r.Motivos.ShouldNotContain(m => m.Contains("sin tipo de artículo"));
    }

    [Fact]
    public void Motivos_van_en_orden_faltantes_errores_de_configuracion_y_cuadre()
    {
        var r = CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(80400, 1), Item(80405, 1), Item(80410, 1), Item(80420, 1)],
            new Dictionary<int, FormulacionArticulo>
            {
                [80400] = Formula(Insumo(80401, "insumo", 0.50000m, 1.00000m)),
                [80405] = Formula(Insumo(80401, "insumo", 0.50000m, 3.00000m)),   // mismo insumo, distinto costo → MP 1.00000 vs Formulado 2.00000
                [80410] = new FormulacionArticulo(3, []),
                [80420] = Formula(Insumo(80421, "Insumo sin tipo", 1.00000m, 1.00000m, control: null)),
            },
            new Dictionary<int, ArticuloCatalogo>
            {
                [80400] = Articulo(80400, "Plato"),
                [80405] = Articulo(80405, "Plato B"),
                [80410] = Articulo(80410, "Triple"),
                [80420] = Articulo(80420, "Sin tipo"),
            },
            Existencias()));   // sin existencias: faltante de 80401 = 1.00000

        r.Motivos.ShouldBe(
        [
            "faltan 1.00000 insumo",
            "el artículo Triple tiene 3 fórmulas autorizadas",
            "el artículo Sin tipo tiene el insumo Insumo sin tipo sin tipo de artículo",
            "el costo formulado no cuadra con las materias primas",
        ]);
    }

    private static ResultadoCalculo CalcularSobre1052(
        ItemSolicitado extra, int idArticulo, FormulacionArticulo formulacion, ArticuloCatalogo catalogo)
    {
        var baseEntrada = EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza);
        return CalculadoraEnsamble.Calcular(EnsamblePos1052.Esperanza, baseEntrada with
        {
            Items = [.. baseEntrada.Items, extra],
            Formulaciones = new Dictionary<int, FormulacionArticulo>(baseEntrada.Formulaciones) { [idArticulo] = formulacion },
            Catalogo = new Dictionary<int, ArticuloCatalogo>(baseEntrada.Catalogo) { [idArticulo] = catalogo },
        });
    }

    private static void SinCambiosEnMateriasPrimas(ResultadoCalculo r)
    {
        r.MateriasPrimas.Count.ShouldBe(14);
        r.TotalMateriasPrimas.Valor.ShouldBe(90.27025m);
        r.Faltantes.ShouldBeEmpty();
        var cuadre = r.Cuadre.ShouldNotBeNull();
        cuadre.NumeroItemsFormulados.ShouldBe(6);
        cuadre.Cuadra.ShouldBeTrue();
    }
}
