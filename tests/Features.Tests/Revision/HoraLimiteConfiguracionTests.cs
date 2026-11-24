using Features.Tests.Infraestructura;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using mix4_product_assembly_service.Common.Configuration;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>
/// La hora límite y el resto de las opciones de la auto-aplicación se validan al arrancar: un valor mal escrito no se corrige en
/// silencio, impide arrancar y el mensaje dice el formato esperado.
/// </summary>
[Collection("Aplicar")]
public class HoraLimiteConfiguracionTests(BaseDatos004Fixture fixture)
{
    private static readonly DateTime Lunes9h = new(2026, 11, 23, 9, 0, 0);

    private ApiFactoryReloj Fabrica(params (string Clave, string? Valor)[] claves) =>
        new(fixture, new RelojAjustable(Lunes9h), claves.ToDictionary(c => c.Clave, c => c.Valor));

    [Fact]
    public void Sin_la_variable_la_hora_limite_es_las_18_00()
    {
        using var factory = Fabrica();

        var opciones = factory.Services.GetRequiredService<IOptions<OpcionesAutoAplicacion>>().Value;

        opciones.HoraLimite.ShouldBe("18:00");
        opciones.HoraLimiteTiempo.ShouldBe(new TimeOnly(18, 0));
        opciones.IntervaloMinutos.ShouldBe(5);
    }

    [Theory]
    [InlineData("07:30", 7, 30)]
    [InlineData("6:15", 6, 15)]
    [InlineData("23:59", 23, 59)]
    [InlineData("00:00", 0, 0)]
    public void Una_hora_en_formato_de_24_horas_se_acepta(string valor, int hora, int minuto)
    {
        using var factory = Fabrica(("EnsamblePos:AutoAplicacion:HoraLimite", valor));

        factory.Services.GetRequiredService<IOptions<OpcionesAutoAplicacion>>().Value.HoraLimiteTiempo
            .ShouldBe(new TimeOnly(hora, minuto));
    }

    [Theory]
    [InlineData("6pm")]
    [InlineData("6:00 PM")]
    [InlineData("25:00")]
    [InlineData("18:60")]
    [InlineData("18")]
    [InlineData("abc")]
    [InlineData("")]
    public void Una_hora_limite_invalida_impide_arrancar_y_el_mensaje_dice_el_formato_esperado(string valor)
    {
        using var factory = Fabrica(("EnsamblePos:AutoAplicacion:HoraLimite", valor));

        var ex = Should.Throw<Exception>(() => factory.CreateClient());

        var texto = ex.ToString();
        texto.ShouldContain("HoraLimite");
        texto.ShouldContain("HH:mm");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("1441")]
    public void Un_intervalo_fuera_de_rango_impide_arrancar(string valor)
    {
        using var factory = Fabrica(("EnsamblePos:AutoAplicacion:IntervaloMinutos", valor));

        Should.Throw<Exception>(() => factory.CreateClient()).ToString().ShouldContain("IntervaloMinutos");
    }

    [Fact]
    public void Con_la_auto_aplicacion_habilitada_el_usuario_de_sistema_debe_ser_un_guid()
    {
        using var factory = Fabrica(
            ("EnsamblePos:AutoAplicacion:Habilitada", "true"),
            ("EnsamblePos:UsuarioSistema", "no-es-un-guid"));

        Should.Throw<Exception>(() => factory.CreateClient()).ToString().ShouldContain("UsuarioSistema");
    }

    [Fact]
    public void Deshabilitada_no_exige_el_usuario_de_sistema()
    {
        using var factory = Fabrica(
            ("EnsamblePos:AutoAplicacion:Habilitada", "false"),
            ("EnsamblePos:UsuarioSistema", ""));

        Should.NotThrow(() => factory.CreateClient());
    }
}
