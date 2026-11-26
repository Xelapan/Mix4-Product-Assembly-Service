using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

/// <summary>
/// Caso sintético de descuadre que usa la prueba de integración de aplicar: Pollo ×6 y Pan con ajo ×6
/// compartiendo el mismo insumo (80050) con cantidad 1.00000 cada uno pero costos distintos (1.00000 y 2.00000).
/// Consolidar toma el primer costo (1.00000) → MP 2.00000 contra Formulado 3.00000; diferencia 1.00000.
/// </summary>
public class DescuadreAplicacionTests
{
    public const int InsumoSintetico = 80050;

    [Fact]
    public void Pollo_y_pan_con_mismo_insumo_y_costos_distintos_no_cuadra()
    {
        var r = CalculadoraEnsamble.Calcular(59, new EntradaCalculo(
            [Item(EnsamblePos1052.Pollo, 6), Item(EnsamblePos1052.PanConAjo, 6)],
            new Dictionary<int, FormulacionArticulo>
            {
                [EnsamblePos1052.Pollo] = Formula(Insumo(InsumoSintetico, "insumo sintetico", 1.00000m, 1.00000m)),
                [EnsamblePos1052.PanConAjo] = Formula(Insumo(InsumoSintetico, "insumo sintetico", 1.00000m, 2.00000m)),
            },
            new Dictionary<int, ArticuloCatalogo>
            {
                [EnsamblePos1052.Pollo] = EnsamblePos1052.Catalogo[EnsamblePos1052.Pollo],
                [EnsamblePos1052.PanConAjo] = EnsamblePos1052.Catalogo[EnsamblePos1052.PanConAjo],
            },
            Existencias((InsumoSintetico, 100.00000m))));

        var cuadre = r.Cuadre.ShouldNotBeNull();
        cuadre.TotalMateriasPrimas.Valor.ShouldBe(2.00000m);
        cuadre.TotalFormulado.Valor.ShouldBe(3.00000m);
        cuadre.Diferencia.Valor.ShouldBe(1.00000m);
        cuadre.Cuadra.ShouldBeFalse();
        r.Faltantes.ShouldBeEmpty();
        r.EsAplicable.ShouldBeFalse();
        r.Motivos.ShouldBe(["el costo formulado no cuadra con las materias primas"]);
    }
}
