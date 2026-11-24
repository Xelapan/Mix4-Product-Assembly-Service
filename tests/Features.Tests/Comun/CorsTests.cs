using Features.Tests.Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Shouldly;
using Xunit;

namespace Features.Tests.Comun;

public class CorsTests(BaseDatosFixture fixture) : IClassFixture<BaseDatosFixture>
{
    private const string OrigenFront = "http://localhost:5173";
    private const string OrigenAjeno = "http://otro.example";
    private const string CabeceraPermitido = "Access-Control-Allow-Origin";

    private HttpClient CrearCliente(string entorno, params string[] origenesConfigurados)
    {
        var fabrica = new ApiFactory(fixture).WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(entorno);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var valores = new Dictionary<string, string?>();
                for (var i = 0; i < origenesConfigurados.Length; i++)
                    valores[$"Cors:Origenes:{i}"] = origenesConfigurados[i];
                config.AddInMemoryCollection(valores);
            });
        });
        return fabrica.CreateClient();
    }

    private static async Task<HttpResponseMessage> PreflightAsync(HttpClient cliente, string origen)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Options, "/catalogos/bodegas");
        peticion.Headers.Add("Origin", origen);
        peticion.Headers.Add("Access-Control-Request-Method", "GET");
        return await cliente.SendAsync(peticion);
    }

    private static string? OrigenPermitido(HttpResponseMessage respuesta) =>
        respuesta.Headers.TryGetValues(CabeceraPermitido, out var valores) ? valores.Single() : null;

    [Fact]
    public async Task Preflight_EnDevelopment_PermiteCualquierOrigen()
    {
        using var cliente = CrearCliente("Development");

        using var respuesta = await PreflightAsync(cliente, OrigenFront);

        OrigenPermitido(respuesta).ShouldNotBeNull();
    }

    [Fact]
    public async Task Preflight_EnProductionSinOrigenesConfigurados_NoPermiteOrigen()
    {
        using var cliente = CrearCliente("Production");

        using var respuesta = await PreflightAsync(cliente, OrigenFront);

        OrigenPermitido(respuesta).ShouldBeNull();
    }

    [Fact]
    public async Task Preflight_EnProductionConOrigenConfigurado_PermiteSoloEseOrigen()
    {
        using var cliente = CrearCliente("Production", OrigenFront);

        using var respuestaConfigurado = await PreflightAsync(cliente, OrigenFront);
        using var respuestaAjeno = await PreflightAsync(cliente, OrigenAjeno);

        OrigenPermitido(respuestaConfigurado).ShouldBe(OrigenFront);
        OrigenPermitido(respuestaAjeno).ShouldBeNull();
    }
}
