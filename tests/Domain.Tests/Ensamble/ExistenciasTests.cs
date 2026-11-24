using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

public class ExistenciasTests
{
    [Fact]
    public void EnsamblePos1052_en_Esperanza_no_tiene_faltantes()
    {
        var r = CalculadoraEnsamble.Calcular(EnsamblePos1052.Esperanza, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

        r.Faltantes.ShouldBeEmpty();
        r.EsAplicable.ShouldBeTrue();
    }

    [Fact]
    public void EnsamblePos1052_en_Parque_Central_le_faltan_24_panes()
    {
        var r = CalculadoraEnsamble.Calcular(ParqueCentral.Id, EnsamblePos1052.Entrada(ParqueCentral.Existencias));

        var faltante = r.Faltantes.ShouldHaveSingleItem();
        faltante.IdArticulo.ShouldBe(EnsamblePos1052.PanQ050);
        faltante.Requerido.Valor.ShouldBe(24.00000m);
        faltante.Existencia.Valor.ShouldBe(0.00000m);
        faltante.Falta.Valor.ShouldBe(24.00000m);
        r.EsAplicable.ShouldBeFalse();
        r.Motivos.ShouldContain("faltan 24.00000 Pan Q0.50");
        r.MateriasPrimas.Count(m => m.ConFaltante).ShouldBe(1);
    }

    [Fact]
    public void Articulo_sin_fila_de_existencia_cuenta_como_cero()
    {
        var r = Calcular(Formula(Insumo(80021, "sin fila", 1.00000m, 1.00000m)), new Dictionary<int, Cantidad>());

        r.Faltantes.ShouldHaveSingleItem().Falta.Valor.ShouldBe(1.00000m);
    }

    [Fact]
    public void Normal_y_gasto_se_comparan_contra_la_suma()
    {
        var r = Calcular(
            Formula(Insumo(80022, "fruta", 0.60000m, 1.00000m), Insumo(80022, "fruta (Gasto)", 0.60000m, 1.00000m, gasto: true)),
            Existencias((80022, 1.00000m)));

        r.MateriasPrimas.Count.ShouldBe(2);
        var faltante = r.Faltantes.ShouldHaveSingleItem();
        faltante.Requerido.Valor.ShouldBe(1.20000m);
        faltante.Falta.Valor.ShouldBe(0.20000m);
        r.MateriasPrimas.ShouldAllBe(m => m.ConFaltante);
    }

    private static ResultadoCalculo Calcular(FormulacionArticulo formulacion, IReadOnlyDictionary<int, Cantidad> existencias) =>
        CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(80020, 1)],
            new Dictionary<int, FormulacionArticulo> { [80020] = formulacion },
            new Dictionary<int, ArticuloCatalogo> { [80020] = Articulo(80020, "Plato") },
            existencias));
}
