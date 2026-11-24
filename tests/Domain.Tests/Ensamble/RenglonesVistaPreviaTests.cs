using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.VistaPrevia;
using mix4_product_assembly_service.Domain.Comun;
using Shouldly;
using static Domain.Tests.Datos.EnsamblePos1053;

namespace Domain.Tests.Ensamble;

/// <summary>
/// Costo y estado por renglón del 1053: R1 Tipico × 3 y R2 Los altos × 2 guardados, R3 Cordon Bleu × 2 en captura.
/// Los costos esperados salen de los costos unitarios por ítem del documento de referencia
/// (Tipico 6.87978, Jamon 0.40178, Frijol volteado 0.57321, Champurrada 0.20328, Cafe Termo 1.68123, Los altos 3.59805,
/// Chorizo 4.24101, Frijol parado 3.09087, Platano frito 0.97524, Cordon Bleu 11.75855, Arroz 0.44244,
/// Macedonia 1.44101, Limonada 1.76470; Huevos revueltos y Pan sin mantequilla sin fórmula, en 0).
/// </summary>
public class RenglonesVistaPreviaTests
{
    private static readonly int[] IdsR3 = [CordonBleu, Arroz, Macedonia, Limonada, PanSinMantequilla];

    private static OpcionDeRenglon O(string tipo, int articulo) => new(tipo, articulo);

    private static readonly RenglonSolicitado R1 = new(101, Tipico, new Cantidad(3m),
        [O("EMBUTIDO", JamonPavo), O("OPCION_FRIJOL", FrijolVolteado), O("PAN_14", Champurrada), O("BEBIDA_CALIENTE", CafeTermo)]);

    private static readonly RenglonSolicitado R2 = new(102, LosAltos, new Cantidad(2m),
        [O("EMBUTIDO", Chorizo), O("OPCION_FRIJOL", FrijolParado), O("OPCION_PLATANO", PlatanoFrito),
         O("OPCION_HUEVO", HuevosRevueltos), O("BEBIDA_CALIENTE", CafeTermo)]);

    private static readonly RenglonSolicitado R3 = new(null, CordonBleu, new Cantidad(2m),
        [O("GUARNICION_1", Arroz), O("GUARNICION_2", Macedonia), O("BEBIDA", Limonada), O("PAN_16", PanSinMantequilla)]);

    private static ResultadoVistaPrevia Vista(IReadOnlyList<RenglonSolicitado>? renglones = null)
    {
        var itemsEnsamblePos = Items.Where(i => !IdsR3.Contains(i.IdArticulo)).ToList();
        var ensamblePos = CalculadoraEnsamble.Calcular(
            59, new EntradaCalculo(itemsEnsamblePos, Formulaciones, Catalogo, ExistenciasEsperanza));
        var total = CalculadoraEnsamble.Calcular(59, Entrada());
        return ConstructorVistaPrevia.Construir(ensamblePos, total, IdsR3, renglones);
    }

    private static IReadOnlyList<FilaRenglon> Renglones() =>
        ConstructorVistaPrevia.ConstruirRenglones([R1, R2, R3], Vista().PorItem);

    [Fact]
    public void Devuelve_un_renglon_por_solicitud_en_el_mismo_orden()
    {
        var renglones = Renglones();

        renglones.Select(r => r.IdRenglon).ShouldBe([101, 102, (int?)null]);
        renglones.Select(r => r.IdPlatillo).ShouldBe([Tipico, LosAltos, CordonBleu]);
        renglones.Select(r => r.Cantidad.Valor).ShouldBe([3m, 2m, 2m]);
    }

    [Fact]
    public void Costo_del_renglon_es_cantidad_por_costo_unitario_del_platillo_mas_el_de_sus_opciones()
    {
        var costos = Renglones().Select(r => r.Costo.Valor).ToList();

        costos.ShouldBe([29.21784m, 27.17280m, 30.81340m]);
    }

    [Fact]
    public void Costo_sale_de_los_costos_unitarios_por_item_sin_otro_redondeo()
    {
        var vista = Vista();
        decimal Unitario(int id) => vista.PorItem.Single(i => i.IdArticulo == id).CostoUnitario.Valor;

        var esperado = Redondeo.A5(2m * (Unitario(CordonBleu) + Unitario(Arroz) + Unitario(Macedonia)
                                         + Unitario(Limonada) + Unitario(PanSinMantequilla)));

        ConstructorVistaPrevia.ConstruirRenglones([R3], vista.PorItem)[0].Costo.Valor.ShouldBe(esperado);
    }

    [Fact]
    public void Cafe_Termo_comparte_costo_unitario_entre_R1_y_R2()
    {
        // Cantidad total 5 en el cálculo: el costo unitario es el mismo en los dos renglones.
        var vista = Vista();
        var unitario = vista.PorItem.Single(i => i.IdArticulo == CafeTermo).CostoUnitario.Valor;
        unitario.ShouldBe(1.68123m);

        var soloCafe = new RenglonSolicitado(1, CafeTermo, new Cantidad(3m), []);
        ConstructorVistaPrevia.ConstruirRenglones([soloCafe], vista.PorItem)[0].Costo.Valor.ShouldBe(5.04369m);
    }

    [Fact]
    public void Estado_del_renglon_es_el_del_platillo_y_el_de_cada_opcion_el_de_su_item()
    {
        var renglones = Renglones();

        renglones.ShouldAllBe(r => r.Estado == EstadoItem.ConFormula);

        renglones[1].Opciones.Single(o => o.IdArticulo == HuevosRevueltos).Estado.ShouldBe(EstadoItem.SinFormula);
        renglones[1].Opciones.Where(o => o.IdArticulo != HuevosRevueltos).ShouldAllBe(o => o.Estado == EstadoItem.ConFormula);
        renglones[2].Opciones.Single(o => o.IdArticulo == PanSinMantequilla).Estado.ShouldBe(EstadoItem.SinFormula);
    }

    [Fact]
    public void Opciones_conservan_tipo_articulo_y_orden()
    {
        var opciones = Renglones()[2].Opciones;

        opciones.Select(o => (o.IdOpcionTipo, o.IdArticulo)).ShouldBe(
            [("GUARNICION_1", Arroz), ("GUARNICION_2", Macedonia), ("BEBIDA", Limonada), ("PAN_16", PanSinMantequilla)]);
    }

    [Fact]
    public void Faltante_de_una_opcion_marca_la_opcion_y_el_renglon_pero_no_el_platillo()
    {
        var renglones = Renglones();

        // Frijol parado (opción de R2) consume el frijol colorado en faltante.
        renglones[1].TieneFaltante.ShouldBeTrue();
        renglones[1].Opciones.Where(o => o.TieneFaltante).ShouldHaveSingleItem().IdArticulo.ShouldBe(FrijolParado);

        renglones[0].TieneFaltante.ShouldBeFalse();
        renglones[0].Opciones.ShouldAllBe(o => !o.TieneFaltante);
        renglones[2].TieneFaltante.ShouldBeFalse();
    }

    [Fact]
    public void Faltante_del_platillo_marca_el_renglon()
    {
        var vista = Vista();
        var frijolParadoComoPlatillo = new RenglonSolicitado(7, FrijolParado, new Cantidad(2m), []);

        var renglon = ConstructorVistaPrevia.ConstruirRenglones([frijolParadoComoPlatillo], vista.PorItem).Single();

        renglon.TieneFaltante.ShouldBeTrue();
        renglon.Estado.ShouldBe(EstadoItem.ConFormula);
    }

    [Fact]
    public void Sin_renglones_devuelve_lista_vacia()
    {
        ConstructorVistaPrevia.ConstruirRenglones([], Vista().PorItem).ShouldBeEmpty();
    }

    [Fact]
    public void Suma_de_costos_de_renglones_cuadra_con_el_costo_de_items_dentro_de_la_tolerancia()
    {
        // Σ renglones = 87.20404; Σ Monto de ítems = 87.20404; sumaPorItem = 87.20402; total de MP = 87.20401.
        var vista = Vista();
        var suma = Renglones().Sum(r => r.Costo.Valor);
        var tolerancia = 0.00001m * vista.PorItem.Count(i => i.Estado == EstadoItem.ConFormula);

        suma.ShouldBe(87.20404m);
        Math.Abs(suma - vista.SumaPorItem.Valor).ShouldBeLessThanOrEqualTo(tolerancia);
        Math.Abs(suma - vista.MontoTotal.Valor).ShouldBeLessThanOrEqualTo(tolerancia);
    }

    [Fact]
    public void Construir_incluye_los_renglones_en_el_resultado()
    {
        var vista = Vista([R1, R2, R3]);

        vista.Renglones.ShouldNotBeNull();
        vista.Renglones.Select(r => r.IdRenglon).ShouldBe([101, 102, (int?)null]);
    }
}
