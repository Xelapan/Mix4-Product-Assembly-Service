using Microsoft.Extensions.Configuration;
using mix4_product_assembly_service.Common.Configuration;
using Shouldly;
using Xunit;

namespace Features.Tests.Comun;

public class ConfiguracionEntidadesTests
{
    private static IConfigurationRoot Crear(Dictionary<string, string?>? valores = null) =>
        new ConfigurationBuilder().AddInMemoryCollection(valores ?? []).Build();

    [Fact]
    public void SinClaves_UsaLosDefectos()
    {
        var config = new ConfiguracionEntidades(Crear());

        config.TiposOrigen.ShouldBe([5, 3, 6, 7]);
        config.TiposDestino.ShouldBeEmpty();
        config.EntidadesDestino.ShouldBeEmpty();
        config.Motivos.ShouldBe([1116, 16, 1129, 46, 43]);
    }

    [Fact]
    public void ConValoresConfigurados_PrevalecenSobreLosDefectos()
    {
        var config = new ConfiguracionEntidades(Crear(new()
        {
            ["Origen:TiposEntidad:0"] = "4",
            ["Destinos:TiposEntidad:0"] = "19",
            ["Destinos:TiposEntidad:1"] = "5",
            ["Destinos:Entidades:0"] = "179",
            ["Motivos:Ids:0"] = "43"
        }));

        config.TiposOrigen.ShouldBe([4]);
        config.TiposDestino.ShouldBe([19, 5]);
        config.EntidadesDestino.ShouldBe([179]);
        config.Motivos.ShouldBe([43]);
    }

    [Fact]
    public void ListaVaciaConfigurada_NoCaeAlDefecto()
    {
        // Un arreglo [] en JSON no genera hijos: la clave existe con valor vacío.
        var config = new ConfiguracionEntidades(Crear(new()
        {
            ["Origen:TiposEntidad"] = "",
            ["Motivos:Ids"] = ""
        }));

        config.TiposOrigen.ShouldBeEmpty();
        config.Motivos.ShouldBeEmpty();
    }

    [Fact]
    public void ArregloVacioEnJson_NoCaeAlDefecto()
    {
        var json = """{ "Origen": { "TiposEntidad": [] }, "Destinos": { "TiposEntidad": [], "Entidades": [] }, "Motivos": { "Ids": [] } }""";
        var raiz = new ConfigurationBuilder()
            .AddJsonStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)))
            .Build();

        var config = new ConfiguracionEntidades(raiz);

        config.TiposOrigen.ShouldBeEmpty();
        config.Motivos.ShouldBeEmpty();
        config.TiposDestino.ShouldBeEmpty();
    }

    [Fact]
    public void VariableDeEntorno_ConDobleGuionBajo_SeEnlazaALaLista()
    {
        const string variable = "Destinos__Entidades__0";
        Environment.SetEnvironmentVariable(variable, "14140");
        try
        {
            var raiz = new ConfigurationBuilder().AddEnvironmentVariables().Build();

            new ConfiguracionEntidades(raiz).EntidadesDestino.ShouldBe([14140]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    [Fact]
    public void SeLeeEnCadaSolicitud_SinCache()
    {
        var raiz = Crear(new() { ["Destinos:Entidades:0"] = "179" });
        var config = new ConfiguracionEntidades(raiz);

        config.EntidadesDestino.ShouldBe([179]);

        raiz["Destinos:Entidades:0"] = "188";

        config.EntidadesDestino.ShouldBe([188]);
    }

    [Fact]
    public void ConfiguracionUnificadaDestinos_HabilitaDestinosYMotivosPorDestinoSinSeccionMotivos()
    {
        var json = """{ "Destinos": { "58": [1116], "179": [1134, 1135, 46] } }""";
        var raiz = new ConfigurationBuilder()
            .AddJsonStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)))
            .Build();

        var config = new ConfiguracionEntidades(raiz);

        config.EntidadesDestino.ShouldBe([58, 179]);
        config.MotivosParaDestino(58).ShouldBe([1116]);
        config.MotivosParaDestino(179).ShouldBe([1134, 1135, 46]);
        config.MotivoPermitidoParaDestino(43, 179).ShouldBeFalse();
        config.MotivoPermitidoParaDestino(46, 179).ShouldBeTrue();
        config.Motivos.ShouldBe([1116, 1134, 1135, 46]);
    }
}
