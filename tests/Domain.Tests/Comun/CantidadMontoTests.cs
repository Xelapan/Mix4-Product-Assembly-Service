using mix4_product_assembly_service.Domain.Comun;
using Shouldly;

namespace Domain.Tests.Comun;

public class CantidadMontoTests
{
    [Fact]
    public void Cantidad_se_redondea_al_construirse()
    {
        new Cantidad(0.004976m).Valor.ShouldBe(0.00498m);
    }

    [Fact]
    public void Monto_se_redondea_al_construirse()
    {
        new Monto(1.2345678m).Valor.ShouldBe(1.23457m);
    }

    [Fact]
    public void Monto_De_chuleta_ahumada()
    {
        // 0.43750 lb × 26.78551 = 11.71866
        Monto.De(new Cantidad(0.43750m), new Monto(26.78551m)).Valor.ShouldBe(11.71866m);
    }

    [Fact]
    public void Suma_de_cantidades_queda_redondeada()
    {
        // aceite 0.01866 (Pollo) + 0.00498 (Chuleta) = 0.02364
        (new Cantidad(0.01866m) + new Cantidad(0.004976m)).Valor.ShouldBe(0.02364m);
    }

    [Fact]
    public void Igualdad_por_valor()
    {
        new Cantidad(1.000001m).ShouldBe(new Cantidad(1m));
        new Monto(2.000004m).ShouldBe(new Monto(2m));
    }
}
