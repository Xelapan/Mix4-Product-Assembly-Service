using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.VistaPrevia;
using mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

/// <summary><see cref="VistaPreviaDto.Desde"/> copia todos los campos del contrato de la API.</summary>
public class VistaPreviaDtoTests
{
    private static Cantidad C(decimal v) => new(v);
    private static Monto M(decimal v) => new(v);

    private static ResultadoVistaPrevia Armar() => new(
        Acumulado:
        [
            new FilaAcumulado(80401, "pr cordon blue", Gasto: false, EnEnsamblePos: C(0), EsteRenglon: C(2), Total: C(2),
                Costo: M(10.97377m), Monto: M(21.94754m), Existencia: C(21m), Estado: EstadoFila.Ok, Falta: null),
            new FilaAcumulado(80412, "frijol colorado", Gasto: false, EnEnsamblePos: C(0.375m), EsteRenglon: C(0), Total: C(0.375m),
                Costo: M(14.7372m), Monto: M(5.52645m), Existencia: C(-3.25025m), Estado: EstadoFila.Faltante, Falta: C(3.62525m)),
            new FilaAcumulado(80410, "sandia", Gasto: true, EnEnsamblePos: C(0), EsteRenglon: C(0.01657m), Total: C(0.01657m),
                Costo: M(18.94743m), Monto: M(0.31395m), Existencia: null, Estado: EstadoFila.Ok, Falta: null),
        ],
        PorItem:
        [
            new FilaItem(6508, "Cordon Bleu", C(2), EstadoItem.ConFormula, SoloIngreso: false, CostoUnitario: M(11.75855m),
                SumaInsumos: M(23.51709m), EsDelRenglon: true, TieneFaltante: false,
                Insumos: [new FilaInsumo(80401, "pr cordon blue", Gasto: false, Cantidad: C(2), Costo: M(10.97377m),
                    Monto: M(21.94754m), ConFaltante: false)]),
            new FilaItem(27738, "Pan sin mantequilla", C(2), EstadoItem.SinFormula, SoloIngreso: true, CostoUnitario: M(0),
                SumaInsumos: M(0), EsDelRenglon: true, TieneFaltante: false, Insumos: []),
            new FilaItem(6538, "Frijol parado", C(2), EstadoItem.ConFormula, SoloIngreso: false, CostoUnitario: M(7.5m),
                SumaInsumos: M(15m), EsDelRenglon: false, TieneFaltante: true,
                Insumos: [new FilaInsumo(80412, "frijol colorado", Gasto: false, Cantidad: C(0.375m), Costo: M(14.7372m),
                    Monto: M(5.52645m), ConFaltante: true)]),
        ],
        MontoEnsamblePos: M(56.39063m),
        MontoRenglon: M(30.81338m),
        MontoTotal: M(87.20401m),
        SumaPorItem: M(87.20402m),
        NumeroLineas: 3,
        Faltantes: [new Faltante(80412, "frijol colorado", C(0.375m), C(-3.25025m), C(3.62525m))],
        EsAplicable: false,
        Motivos: ["faltan 3.62525 frijol colorado"],
        Renglones:
        [
            new FilaRenglon(IdRenglon: 12, IdPlatillo: 6538, Cantidad: C(2), Costo: M(6.18174m), Estado: EstadoItem.ConFormula,
                TieneFaltante: true,
                Opciones: [new FilaOpcionRenglon("OPCION_FRIJOL", 6538, EstadoItem.ConFormula, TieneFaltante: true)]),
            new FilaRenglon(IdRenglon: null, IdPlatillo: 6508, Cantidad: C(2), Costo: M(30.8134m), Estado: EstadoItem.ConFormula,
                TieneFaltante: false,
                Opciones: [new FilaOpcionRenglon("PAN_16", 27738, EstadoItem.SinFormula, TieneFaltante: false)]),
        ]);

    [Fact]
    public void Desde_CopiaMontosNumeroDeLineasYBanderas()
    {
        var dto = VistaPreviaDto.Desde(Armar());

        dto.MontoEnsamblePos.ShouldBe(56.39063m);
        dto.MontoRenglon.ShouldBe(30.81338m);
        dto.MontoTotal.ShouldBe(87.20401m);
        dto.SumaPorItem.ShouldBe(87.20402m);
        dto.NumeroLineas.ShouldBe(3);
        dto.EsAplicable.ShouldBeFalse();
        dto.Motivos.ShouldBe(["faltan 3.62525 frijol colorado"]);
    }

    [Fact]
    public void Desde_CopiaElAcumuladoConEstadoEnTexto()
    {
        var dto = VistaPreviaDto.Desde(Armar());

        dto.Acumulado.Count.ShouldBe(3);

        var ok = dto.Acumulado[0];
        ok.IdArticulo.ShouldBe(80401);
        ok.Nombre.ShouldBe("pr cordon blue");
        ok.Gasto.ShouldBeFalse();
        ok.EnEnsamblePos.ShouldBe(0m);
        ok.EsteRenglon.ShouldBe(2m);
        ok.Total.ShouldBe(2m);
        ok.Costo.ShouldBe(10.97377m);
        ok.Monto.ShouldBe(21.94754m);
        ok.Existencia.ShouldBe(21m);
        ok.Estado.ShouldBe("ok");
        ok.Falta.ShouldBeNull();

        var faltante = dto.Acumulado[1];
        faltante.Estado.ShouldBe("faltante");
        faltante.EnEnsamblePos.ShouldBe(0.375m);
        faltante.Existencia.ShouldBe(-3.25025m);
        faltante.Falta.ShouldBe(3.62525m);

        var gasto = dto.Acumulado[2];
        gasto.Gasto.ShouldBeTrue();
        gasto.Existencia.ShouldBeNull();
    }

    [Fact]
    public void Desde_CopiaPorItemConInsumos()
    {
        var dto = VistaPreviaDto.Desde(Armar());

        dto.PorItem.Count.ShouldBe(3);

        var cordon = dto.PorItem[0];
        cordon.IdArticulo.ShouldBe(6508);
        cordon.Nombre.ShouldBe("Cordon Bleu");
        cordon.Cantidad.ShouldBe(2m);
        cordon.Estado.ShouldBe("ConFormula");
        cordon.SoloIngreso.ShouldBeFalse();
        cordon.CostoUnitario.ShouldBe(11.75855m);
        cordon.SumaInsumos.ShouldBe(23.51709m);
        cordon.EsDelRenglon.ShouldBeTrue();
        cordon.TieneFaltante.ShouldBeFalse();

        var insumo = cordon.Insumos.ShouldHaveSingleItem();
        insumo.IdArticulo.ShouldBe(80401);
        insumo.Nombre.ShouldBe("pr cordon blue");
        insumo.Gasto.ShouldBeFalse();
        insumo.Cantidad.ShouldBe(2m);
        insumo.Costo.ShouldBe(10.97377m);
        insumo.Monto.ShouldBe(21.94754m);
        insumo.ConFaltante.ShouldBeFalse();

        var sinFormula = dto.PorItem[1];
        sinFormula.SoloIngreso.ShouldBeTrue();
        sinFormula.Estado.ShouldBe("SinFormula");
        sinFormula.Insumos.ShouldBeEmpty();

        var conFaltante = dto.PorItem[2];
        conFaltante.TieneFaltante.ShouldBeTrue();
        conFaltante.Insumos.ShouldHaveSingleItem().ConFaltante.ShouldBeTrue();
    }

    [Fact]
    public void Desde_CopiaLosFaltantes()
    {
        var dto = VistaPreviaDto.Desde(Armar());

        var faltante = dto.Faltantes.ShouldHaveSingleItem();
        faltante.IdArticulo.ShouldBe(80412);
        faltante.Nombre.ShouldBe("frijol colorado");
        faltante.Requerido.ShouldBe(0.375m);
        faltante.Existencia.ShouldBe(-3.25025m);
        faltante.Falta.ShouldBe(3.62525m);
    }

    [Fact]
    public void Desde_CopiaLosRenglonesConCostoEstadoYOpciones()
    {
        var dto = VistaPreviaDto.Desde(Armar());

        dto.Renglones.Count.ShouldBe(2);

        var guardado = dto.Renglones[0];
        guardado.IdRenglon.ShouldBe(12);
        guardado.IdPlatillo.ShouldBe(6538);
        guardado.Cantidad.ShouldBe(2m);
        guardado.Costo.ShouldBe(6.18174m);
        guardado.Estado.ShouldBe("ConFormula");
        guardado.TieneFaltante.ShouldBeTrue();
        var opcionConFaltante = guardado.Opciones.ShouldHaveSingleItem();
        opcionConFaltante.IdOpcionTipo.ShouldBe("OPCION_FRIJOL");
        opcionConFaltante.IdArticulo.ShouldBe(6538);
        opcionConFaltante.TieneFaltante.ShouldBeTrue();

        var enCaptura = dto.Renglones[1];
        enCaptura.IdRenglon.ShouldBeNull();
        enCaptura.Costo.ShouldBe(30.8134m);
        var opcionSinFormula = enCaptura.Opciones.ShouldHaveSingleItem();
        opcionSinFormula.Estado.ShouldBe("SinFormula");
        opcionSinFormula.TieneFaltante.ShouldBeFalse();
    }

    [Fact]
    public void Desde_SinRenglonesEnElResultado_DevuelveListaVacia()
    {
        var sinRenglones = Armar() with { Renglones = null };

        VistaPreviaDto.Desde(sinRenglones).Renglones.ShouldBeEmpty();
    }

    [Fact]
    public void Desde_ElFaltanteTraeLaUnidadDelArticuloOVaciaSiNoHay()
    {
        var conUnidad = VistaPreviaDto.Desde(Armar(), new Dictionary<int, string> { [80412] = "libra" });
        var sinUnidad = VistaPreviaDto.Desde(Armar(), new Dictionary<int, string>());
        var sinDiccionario = VistaPreviaDto.Desde(Armar());

        conUnidad.Faltantes.ShouldHaveSingleItem().Unidad.ShouldBe("libra");
        sinUnidad.Faltantes.ShouldHaveSingleItem().Unidad.ShouldBe(string.Empty);
        sinDiccionario.Faltantes.ShouldHaveSingleItem().Unidad.ShouldBe(string.Empty);
    }
}
