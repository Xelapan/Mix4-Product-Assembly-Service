using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class ItemsAEnsamblarTests
{
    private static readonly DateTime FechaFija = new(2026, 10, 26, 12, 0, 0);

    [Fact]
    public void ItemsAEnsamblar_ConEnsamblePos1052_GeneraExactamenteLos10ItemsConCantidadesCorrectas()
    {
        // ensamble 1052:
        var doc = EnsamblePos.Crear(59, "87101adf-9d1e-450f-bc45-e41c42f360cb", FechaFija);

        doc.AgregarRenglon(15709, new Cantidad(4), [
            new OpcionElegida("GUARNICION_1", 6469),
            new OpcionElegida("BEBIDA", 18182),
            new OpcionElegida("PAN_16", 6545)
        ], Configuraciones.PolloALaPlancha);

        doc.AgregarRenglon(15709, new Cantidad(2), [
            new OpcionElegida("GUARNICION_1", 6469),
            new OpcionElegida("BEBIDA", 6608),
            new OpcionElegida("PAN_16", 27738)
        ], Configuraciones.PolloALaPlancha);

        doc.AgregarRenglon(25523, new Cantidad(2), [
            new OpcionElegida("GUARNICION_1", 6540),
            new OpcionElegida("GUARNICION_2", 18817),
            new OpcionElegida("BEBIDA_FRIA", 18182),
            new OpcionElegida("PAN_14", 6545),
            new OpcionElegida("PAN_16", 27739)
        ], Configuraciones.ChuletaCerdo);

        var items = doc.ItemsAEnsamblar();

        var sumados = items
            .GroupBy(i => i.IdArticulo)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Cantidad.Valor));

        sumados.Count.ShouldBe(10);

        sumados[15709].ShouldBe(6m);
        sumados[25523].ShouldBe(2m);
        sumados[6469].ShouldBe(6m);
        sumados[6540].ShouldBe(2m);
        sumados[18182].ShouldBe(6m);
        sumados[6545].ShouldBe(6m);
        sumados[6608].ShouldBe(2m);
        sumados[27738].ShouldBe(2m);
        sumados[18817].ShouldBe(2m);
        sumados[27739].ShouldBe(2m);
    }

    [Fact]
    public void ItemsAEnsamblar_RenglonSinOpciones_AportaSoloElPlatillo()
    {
        var doc = EnsamblePos.Crear(59, "usuario-guid", FechaFija);
        doc.AgregarRenglon(15709, new Cantidad(3), [], Configuraciones.PolloALaPlancha);

        var items = doc.ItemsAEnsamblar();

        items.Count.ShouldBe(1);
        items[0].IdArticulo.ShouldBe(15709);
        items[0].Cantidad.Valor.ShouldBe(3m);
    }

    [Fact]
    public void ItemsAEnsamblar_MismoArticuloElegidoEnDosTiposDelMismoRenglon_AportaDobleCantidad()
    {
        // Arroz (6540) elegido en GUARNICION_1 y GUARNICION_2 del mismo renglón aporta 2 × cantidad
        var doc = EnsamblePos.Crear(59, "usuario-guid", FechaFija);
        doc.AgregarRenglon(6508, new Cantidad(2), [
            new OpcionElegida("GUARNICION_1", 6540),
            new OpcionElegida("GUARNICION_2", 6540)
        ], Configuraciones.CordonBleu);

        var items = doc.ItemsAEnsamblar();

        var sumados = items
            .GroupBy(i => i.IdArticulo)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Cantidad.Valor));

        sumados[6508].ShouldBe(2m);
        sumados[6540].ShouldBe(4m); // 2 en GUARNICION_1 + 2 en GUARNICION_2 = 4
    }
}
