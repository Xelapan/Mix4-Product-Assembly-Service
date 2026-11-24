using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>GET /api/ensambles/pos/revision/{id}</c>: detalle y vista previa de solo lectura para el revisor del destino.</summary>
[Collection("Aplicar")]
public class DetalleRevisionTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> EnRevisionAsync(int destino = Gth)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, new DateTime(2026, 11, 23, 9, 0, 0), new DateTime(2026, 11, 24, 18, 0, 0));
        return id;
    }

    [Fact]
    public async Task El_revisor_ve_el_detalle_completo_y_la_vista_previa_sin_la_bodega_de_origen()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/revision/{id}");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var json = JsonDocument.Parse(texto).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("EnRevision");
        json.GetProperty("bodega").GetString().ShouldBe("111CAF");
        json.GetProperty("destino").GetString().ShouldBe("GTH");
        json.GetProperty("responsable").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);
        json.GetProperty("observaciones").GetString().ShouldContain("Almuerzo personal turno mañana");
        json.GetProperty("renglones").GetArrayLength().ShouldBe(3);
        json.GetProperty("renglones")[0].GetProperty("opciones").GetArrayLength().ShouldBeGreaterThan(0);
        json.GetProperty("fechaEnvio").GetDateTime().ShouldBe(new DateTime(2026, 11, 23, 9, 0, 0));
        json.GetProperty("fechaLimite").GetDateTime().ShouldBe(new DateTime(2026, 11, 24, 18, 0, 0));

        var vista = json.GetProperty("vistaPrevia");
        vista.GetProperty("esAplicable").GetBoolean().ShouldBeTrue();
        vista.GetProperty("faltantes").GetArrayLength().ShouldBe(0);
        vista.GetProperty("acumulado").GetArrayLength().ShouldBeGreaterThan(0);
        vista.GetProperty("porItem").GetArrayLength().ShouldBeGreaterThan(0);

        // Nunca el código de empleado ni el DPI.
        texto.ShouldNotContain(AplicarHttp.CodigoValido);
        texto.ShouldNotContain("dpi", Case.Insensitive);
    }

    [Fact]
    public async Task La_vista_previa_muestra_los_faltantes_de_existencia_de_la_cafeteria()
    {
        var id = await EnRevisionAsync();
        await Siembra1052.FijarExistenciaAsync(Cs, Esperanza, EnsamblePos1052.PanQ050, 0m);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/revision/{id}");

        var vista = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement.GetProperty("vistaPrevia");
        vista.GetProperty("esAplicable").GetBoolean().ShouldBeFalse();
        vista.GetProperty("faltantes").EnumerateArray().Single().GetProperty("idArticulo").GetInt32().ShouldBe(EnsamblePos1052.PanQ050);
    }

    [Fact]
    public async Task Sin_el_rol_de_revision_responde_403()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await client.GetAsync($"/api/ensambles/pos/revision/{id}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Un_ensamble_de_otro_destino_inexistente_o_que_no_esta_en_revision_responde_404()
    {
        var deOtroDestino = await EnRevisionAsync(ParqueCentral);
        var borrador = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await client.GetAsync($"/api/ensambles/pos/revision/{deOtroDestino}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync($"/api/ensambles/pos/revision/{borrador}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync("/api/ensambles/pos/revision/987654")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
