using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;

namespace Domain.Tests.EnsambleCafeteria;

public class ItemsDeTests
{
    [Fact]
    public void Platillo_y_cada_opcion_con_la_cantidad_del_renglon()
    {
        var items = Renglon.ItemsDe(15709, new Cantidad(4),
        [
            new OpcionElegida("GUARNICION_1", 6469),
            new OpcionElegida("BEBIDA", 18182),
            new OpcionElegida("PAN_16", 6545)
        ]);

        items.Select(i => i.IdArticulo).ShouldBe([15709, 6469, 18182, 6545]);
        items.ShouldAllBe(i => i.Cantidad.Valor == 4.00000m);
    }

    [Fact]
    public void Sin_opciones_solo_el_platillo()
    {
        var items = Renglon.ItemsDe(15709, new Cantidad(3), []);

        var item = items.ShouldHaveSingleItem();
        item.IdArticulo.ShouldBe(15709);
        item.Cantidad.Valor.ShouldBe(3.00000m);
    }

    [Fact]
    public void Mismo_articulo_en_dos_tipos_da_dos_items()
    {
        var items = Renglon.ItemsDe(6508, new Cantidad(2),
        [
            new OpcionElegida("GUARNICION_1", 6540),
            new OpcionElegida("GUARNICION_2", 6540)
        ]);

        items.Count.ShouldBe(3);
        items.Count(i => i.IdArticulo == 6540).ShouldBe(2);
        items.Where(i => i.IdArticulo == 6540).ShouldAllBe(i => i.Cantidad.Valor == 2.00000m);
    }
}
