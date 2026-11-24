using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

/// <summary>
/// Caso sintético de descuadre que usa la prueba de integración de aplicar: Pollo ×6 con una
/// fórmula de un solo insumo de monto 0.00003. El costo unitario A5(0.00003 / 6) = 0.00001 da un ingreso de 0.00006
/// contra un egreso de 0.00003: diferencia 0.00003 contra una tolerancia de 0.00001 (un ítem con fórmula).
/// </summary>
public class DescuadreAplicacionTests
{
    public const int InsumoSintetico = 80050;

    [Fact]
    public void Pollo_por_seis_con_insumo_de_monto_cero_punto_cero_cero_cero_tres_no_cuadra()
    {
        var r = CalculadoraEnsamble.Calcular(59, new EntradaCalculo(
            [Item(EnsamblePos1052.Pollo, 6)],
            new Dictionary<int, FormulacionArticulo>
            {
                [EnsamblePos1052.Pollo] = Formula(Insumo(InsumoSintetico, "insumo sintetico", 0.00001m, 3.00000m)),
            },
            new Dictionary<int, ArticuloCatalogo> { [EnsamblePos1052.Pollo] = EnsamblePos1052.Catalogo[EnsamblePos1052.Pollo] },
            Existencias((InsumoSintetico, 100.00000m))));

        var cuadre = r.Cuadre.ShouldNotBeNull();
        cuadre.TotalMateriasPrimas.Valor.ShouldBe(0.00003m);
        cuadre.TotalFormulado.Valor.ShouldBe(0.00006m);
        cuadre.Diferencia.Valor.ShouldBe(0.00003m);
        cuadre.Tolerancia.Valor.ShouldBe(0.00001m);
        cuadre.Cuadra.ShouldBeFalse();
        r.Faltantes.ShouldBeEmpty();
        r.EsAplicable.ShouldBeFalse();
        r.Motivos.ShouldBe(["el costo formulado no cuadra con las materias primas"]);
    }
}
