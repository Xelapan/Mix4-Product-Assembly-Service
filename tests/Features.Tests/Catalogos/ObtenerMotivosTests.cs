using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Features.Tests.Infraestructura;
using mix4_product_assembly_service.Features.Catalogos.ObtenerMotivos;
using Shouldly;
using Xunit;

namespace Features.Tests.Catalogos;

public class ObtenerMotivosTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public ObtenerMotivosTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture);
    }

    private static HttpClient CrearClienteAutenticado(ApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static Dictionary<string, string?> ConfiguracionMotivos(params int[] ids)
    {
        var valores = new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "5",
            ["Destinos:TiposEntidad"] = "",
            ["Destinos:Entidades"] = "",
            ["Motivos:Ids"] = ids.Length == 0 ? "" : null
        };
        for (var i = 0; i < ids.Length; i++) valores[$"Motivos:Ids:{i}"] = ids[i].ToString();
        return valores;
    }

    private async Task<List<MotivoDto>> MotivosAsync(IReadOnlyDictionary<string, string?> configuracion)
    {
        using var factory = new ApiFactory(_fixture, configuracion);
        var client = CrearClienteAutenticado(factory, TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/motivos");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<List<MotivoDto>>())!;
    }

    [Fact]
    public async Task ObtenerMotivos_SinToken_Devuelve401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/ensambles/catalogos/motivos");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ObtenerMotivos_SinConfiguracion_DevuelveLosCincoPorDefectoEnElOrdenDeLaLista()
    {
        var client = CrearClienteAutenticado(_factory, TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/motivos");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var motivos = await response.Content.ReadFromJsonAsync<List<MotivoDto>>();
        motivos.ShouldNotBeNull();
        motivos.Select(m => m.IdMotivo).ShouldBe([1116, 16, 1129, 46, 43]);
        motivos.Select(m => m.Nombre).ShouldBe(
            ["Control de Calidad DEIN", "Promociones", "Degustaciones", "Capacitaciones", "Consumo Personal"]);
    }

    [Fact]
    public async Task ObtenerMotivos_UnIdInexistenteOUnoDeBaja_NoAparece()
    {
        // 44 está de baja en el esquema y 999999 no existe
        var motivos = await MotivosAsync(ConfiguracionMotivos(43, 44, 999999, 46));

        motivos.Select(m => m.IdMotivo).ShouldBe([43, 46]);
    }

    [Fact]
    public async Task ObtenerMotivos_CambiarLaConfiguracion_CambiaElCatalogoSinRecompilar()
    {
        (await MotivosAsync(ConfiguracionMotivos(46, 43))).Select(m => m.IdMotivo).ShouldBe([46, 43]);
        (await MotivosAsync(ConfiguracionMotivos(1129))).Select(m => m.IdMotivo).ShouldBe([1129]);
        (await MotivosAsync(ConfiguracionMotivos())).ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerMotivos_ConSoloUsados_SinEnsamblesCreados_DevuelveVacio()
    {
        using var factory = new ApiFactory(_fixture, ConfiguracionMotivos(43, 44, 999999, 46));
        var client = CrearClienteAutenticado(factory, TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/motivos?soloUsados=true");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var motivos = await response.Content.ReadFromJsonAsync<List<MotivoDto>>();
        motivos.ShouldNotBeNull();
        motivos.ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerMotivos_ConIdDestino_DevuelveSoloMotivosConfiguradosParaEseDestino()
    {
        var configuracion = new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "5",
            ["Motivos:Ids:0"] = "43",
            ["Destinos:58:0"] = "1116",
            ["Destinos:188:0"] = "16",
            ["Destinos:188:1"] = "1129",
        };
        using var factory = new ApiFactory(_fixture, configuracion);
        var client = CrearClienteAutenticado(factory, TokenPruebas.GenerarTokenUsuarioA());

        var de58 = await client.GetFromJsonAsync<List<MotivoDto>>("/api/ensambles/catalogos/motivos?idDestino=58");
        de58!.Select(m => m.IdMotivo).ShouldBe([1116]);

        var de188 = await client.GetFromJsonAsync<List<MotivoDto>>("/api/ensambles/catalogos/motivos?idDestino=188");
        de188!.Select(m => m.IdMotivo).ShouldBe([16, 1129]);

        var fallback = await client.GetFromJsonAsync<List<MotivoDto>>("/api/ensambles/catalogos/motivos?idDestino=70373");
        fallback!.Select(m => m.IdMotivo).ShouldBe([43]);
    }
}
