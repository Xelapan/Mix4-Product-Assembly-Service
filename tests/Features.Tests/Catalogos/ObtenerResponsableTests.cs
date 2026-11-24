using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Catalogos;

public class ObtenerResponsableTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public ObtenerResponsableTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture);
    }

    private HttpClient Cliente(string? token)
    {
        var client = _factory.CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private const string Ruta = "/api/ensambles/catalogos/responsables";

    private static Task<HttpResponseMessage> ConsultarAsync(HttpClient client, string? codigo) =>
        client.PostAsJsonAsync(Ruta, new { codigoEmpleado = codigo });

    [Fact]
    public async Task Un_codigo_de_una_entidad_tipo_8_de_alta_devuelve_solo_id_y_nombre()
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), "7499");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        json.GetProperty("idEntidad").GetInt32().ShouldBe(98001);
        json.GetProperty("nombre").GetString().ShouldBe("Responsable Alta");
        json.EnumerateObject().Select(p => p.Name).ShouldBe(["idEntidad", "nombre"], ignoreOrder: true);
    }

    [Fact]
    public async Task El_codigo_con_espacios_a_los_lados_se_recorta_antes_de_buscar()
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), " 7499 ");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement
            .GetProperty("idEntidad").GetInt32().ShouldBe(98001);
    }

    [Fact]
    public async Task Un_codigo_repetido_devuelve_la_entidad_de_mayor_id()
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), "7600");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement
            .GetProperty("idEntidad").GetInt32().ShouldBe(98005);
    }

    [Theory]
    [InlineData("9999999999999")]       // no existe
    [InlineData("7501")]                // entidad de otro tipo
    [InlineData("7500")]                // tipo 8 dada de baja
    [InlineData(AplicarHttp.DpiTipo10)] // el DPI del tipo 10 ya no identifica a nadie
    public async Task Un_codigo_inexistente_de_otro_tipo_o_de_baja_devuelve_404(string codigo)
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), codigo);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound, await respuesta.Content.ReadAsStringAsync());
        (await respuesta.Content.ReadAsStringAsync()).ShouldNotContain(codigo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234567890123456789012345678901234567890X")]
    public async Task Un_codigo_vacio_o_de_mas_de_50_caracteres_devuelve_400(string codigo)
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), codigo);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_codigo_de_50_caracteres_no_se_rechaza_por_longitud()
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), new string('7', 50));

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Sin_cuerpo_devuelve_400()
    {
        var respuesta = await Cliente(TokenPruebas.GenerarTokenUsuarioA()).PostAsync(Ruta, null);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_cuerpo_sin_codigo_devuelve_400()
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), null);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task El_codigo_no_viaja_en_la_url_de_la_peticion()
    {
        var respuesta = await ConsultarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), "7499");

        respuesta.RequestMessage!.RequestUri!.ToString().ShouldNotContain("7499");
    }

    [Fact]
    public async Task Sin_sesion_devuelve_401()
    {
        var respuesta = await ConsultarAsync(Cliente(null), "7499");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Sin_ninguna_bodega_de_origen_permitida_devuelve_403()
    {
        // Un tipo de origen sin entidades deja sin bodegas permitidas a cualquier usuario.
        var configuracion = new Dictionary<string, string?> { ["Origen:TiposEntidad:0"] = "999" };
        using var factory = new ApiFactory(_fixture, configuracion);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await ConsultarAsync(client, "7499");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Forbidden, await respuesta.Content.ReadAsStringAsync());
    }
}
