using mix4_product_assembly_service.Domain.Comun;
using Shouldly;

namespace Domain.Tests.Comun;

public class RedondeoTests
{
    [Theory]
    [InlineData("0.004976", "0.00498")]   // aceite de la Chuleta (ensamble 1052, regla de 5 decimales)
    [InlineData("8.993905", "8.99391")]   // Chuleta 17.98781 ÷ 2 (ensamble 1052, regla de cuadre)
    [InlineData("0.016425", "0.01643")]   // aderezo de la ensalada × 6 (derivado de la receta)
    [InlineData("0.000005", "0.00001")]   // la mitad se aleja del cero, no al par
    [InlineData("-0.000005", "-0.00001")]
    public void A5_redondea_a_5_decimales_alejandose_del_cero(string valor, string esperado)
    {
        Redondeo.A5(decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture))
            .ShouldBe(decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void A5_costo_unitario_del_pollo()
    {
        // Regla de cuadre del ensamble 1052: 55.17289 ÷ 6 = 9.195481… → 9.19548
        Redondeo.A5(55.17289m / 6m).ShouldBe(9.19548m);
    }
}
