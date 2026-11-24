using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>GET /api/ensambles/pos/revision</c>: lo que está por revisar en los destinos del usuario, sin filtro de fechas.</summary>
[Collection("Aplicar")]
public class ListarPorRevisarTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Ensamble 1052 de Esperanza hacia el destino indicado, ya En revisión con la fecha de envío dada.</summary>
    private async Task<int> EnRevisionAsync(int destino, DateTime fechaEnvio, DateTime? fecha = null)
    {
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        if (fecha is { } f) await ConsultasAplicar.FijarFechaAsync(Cs, id, f);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, fechaEnvio, fechaEnvio.Date.AddDays(1).AddHours(18));
        return id;
    }

    private static async Task<List<JsonElement>> Lista(HttpResponseMessage respuesta)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        return JsonDocument.Parse(texto).RootElement.EnumerateArray().ToList();
    }

    private static List<int> Ids(IEnumerable<JsonElement> filas) =>
        filas.Select(e => e.GetProperty("idEnsamblePos").GetInt32()).ToList();

    [Fact]
    public async Task Sin_el_rol_de_revision_responde_403()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await client.GetAsync("/api/ensambles/pos/revision")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Sin_sesion_responde_401()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = factory.CreateClient();

        (await client.GetAsync("/api/ensambles/pos/revision")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Trae_los_pendientes_de_cualquier_fecha_de_sus_destinos_y_no_los_de_otros_ni_borradores_ni_aplicados()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var antiguo = await EnRevisionAsync(Gth, new DateTime(2026, 11, 20, 9, 0, 0), fecha: new DateTime(2020, 1, 5, 8, 0, 0));
        var reciente = await EnRevisionAsync(Gth, new DateTime(2026, 11, 22, 15, 30, 0));
        var deOtroDestino = await EnRevisionAsync(ParqueCentral, new DateTime(2026, 11, 21, 10, 0, 0));
        var borrador = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var aplicado = await EnRevisionAsync(Gth, new DateTime(2026, 11, 19, 10, 0, 0));
        await ConsultasAplicar.FijarEstadoAsync(Cs, aplicado, 1);
        using var factory = new ApiFactoryAplicar(fixture);

        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());
        var delRevisorGth = Ids(await Lista(await soloGth.GetAsync("/api/ensambles/pos/revision")));
        delRevisorGth.ShouldContain(antiguo);
        delRevisorGth.ShouldContain(reciente);
        delRevisorGth.ShouldNotContain(deOtroDestino);
        delRevisorGth.ShouldNotContain(borrador);
        delRevisorGth.ShouldNotContain(aplicado);
        // Del más antiguo al más reciente por fecha de envío.
        delRevisorGth.IndexOf(antiguo).ShouldBeLessThan(delRevisorGth.IndexOf(reciente));

        using var general = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        Ids(await Lista(await general.GetAsync("/api/ensambles/pos/revision"))).ShouldContain(deOtroDestino);

        // El revisor de Parque Central solo ve lo de su destino: nada de GTH.
        using var soloParque = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloParque());
        var delParque = Ids(await Lista(await soloParque.GetAsync("/api/ensambles/pos/revision")));
        delParque.ShouldContain(deOtroDestino);
        delParque.ShouldNotContain(antiguo);
        delParque.ShouldNotContain(reciente);
    }

    [Fact]
    public async Task Cada_fila_trae_los_campos_del_listado_y_el_responsable_solo_por_nombre()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await EnRevisionAsync(Gth, new DateTime(2026, 11, 23, 9, 0, 0));
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var respuesta = await client.GetAsync("/api/ensambles/pos/revision");

        var fila = (await Lista(respuesta)).Single(e => e.GetProperty("idEnsamblePos").GetInt32() == id);
        fila.GetProperty("idBodega").GetInt32().ShouldBe(Esperanza);
        fila.GetProperty("bodega").GetString().ShouldBe("111CAF");
        fila.GetProperty("idUsuarioMix3").GetString().ShouldBe(TokenPruebas.UsuarioAId);
        fila.GetProperty("usuarioEnvio").GetString().ShouldNotBeNullOrEmpty();
        fila.GetProperty("motivo").GetString().ShouldBe("Consumo Personal");
        fila.GetProperty("idDestino").GetInt32().ShouldBe(Gth);
        fila.GetProperty("renglones").GetInt32().ShouldBe(3);
        var costoLista = fila.GetProperty("costo").GetDecimal();
        costoLista.ShouldBeGreaterThan(0m);
        fila.GetProperty("idResponsable").GetInt32().ShouldBe(AplicarHttp.IdResponsableValido);
        fila.GetProperty("responsable").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);
        fila.GetProperty("fechaEnvio").GetDateTime().ShouldBe(new DateTime(2026, 11, 23, 9, 0, 0));
        fila.GetProperty("fechaLimite").GetDateTime().ShouldBe(new DateTime(2026, 11, 24, 18, 0, 0));
        (await respuesta.Content.ReadAsStringAsync()).ShouldNotContain(AplicarHttp.CodigoValido);

        var detalle = JsonDocument.Parse(
            await (await client.GetAsync($"/api/ensambles/pos/revision/{id}")).Content.ReadAsStringAsync()).RootElement;
        var sumaRenglones = detalle.GetProperty("vistaPrevia").GetProperty("renglones")
            .EnumerateArray().Sum(r => r.GetProperty("costo").GetDecimal());
        costoLista.ShouldBe(sumaRenglones);
    }
}
