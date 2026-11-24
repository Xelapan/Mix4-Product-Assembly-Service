using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;

namespace Domain.Tests.EnsambleCafeteria;

public class ReglasRenglonTests
{
    [Fact]
    public void Dos_opciones_en_un_tipo_se_rechazan()
    {
        OpcionElegida[] opciones = [new("BEBIDA", 18182), new("BEBIDA", 6584)];

        var ex = Should.Throw<ReglaNegocioException>(
            () => ReglasRenglon.Validar(15709, opciones, Configuraciones.PolloALaPlancha));

        ex.Message.ShouldBe("No se permite más de una opción por tipo de opción.");
    }

    [Fact]
    public void Opcion_no_configurada_se_rechaza()
    {
        OpcionElegida[] opciones = [new("BEBIDA", 99999)];

        var ex = Should.Throw<ReglaNegocioException>(
            () => ReglasRenglon.Validar(15709, opciones, Configuraciones.PolloALaPlancha));

        ex.Message.ShouldBe("La opción 99999 no está configurada para el tipo BEBIDA en el platillo 15709.");
    }

    [Fact]
    public void Tipo_no_configurado_se_rechaza()
    {
        OpcionElegida[] opciones = [new("SOPA", 80602)];

        Should.Throw<ReglaNegocioException>(
            () => ReglasRenglon.Validar(15709, opciones, Configuraciones.PolloALaPlancha));
    }

    [Fact]
    public void Platillo_que_no_es_plato_fuerte_se_rechaza()
    {
        var ex = Should.Throw<ReglaNegocioException>(
            () => ReglasRenglon.Validar(80600, [], Configuraciones.SinFormula));

        ex.Message.ShouldBe("El platillo 80600 no es un plato fuerte válido.");
    }

    [Fact]
    public void Lista_vacia_es_valida()
    {
        Should.NotThrow(() => ReglasRenglon.Validar(15709, [], Configuraciones.PolloALaPlancha));
    }

    [Fact]
    public void Opciones_configuradas_en_tipos_distintos_son_validas()
    {
        OpcionElegida[] opciones = [new("GUARNICION_1", 6469), new("BEBIDA", 18182), new("PAN_16", 6545)];

        Should.NotThrow(() => ReglasRenglon.Validar(15709, opciones, Configuraciones.PolloALaPlancha));
    }

    [Fact]
    public void Mismo_articulo_en_dos_tipos_distintos_es_valido()
    {
        OpcionElegida[] opciones = [new("GUARNICION_1", 6540), new("GUARNICION_2", 6540)];

        Should.NotThrow(() => ReglasRenglon.Validar(6508, opciones, Configuraciones.CordonBleu));
    }
}
