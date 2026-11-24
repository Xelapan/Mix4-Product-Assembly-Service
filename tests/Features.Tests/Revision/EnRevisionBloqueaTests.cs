using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>Un ensamble En revisión no se edita ni se elimina; su ticket y su vista previa siguen disponibles.</summary>
[Collection("Aplicar")]
public class EnRevisionBloqueaTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private const string Bloqueado = "El ensamble está en revisión y no se puede modificar.";
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
        return client;
    }

    private async Task<int> EnRevisionAsync()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var ahora = DateTime.Now;
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, ahora, ahora.Date.AddDays(1).AddHours(18));
        return id;
    }

    private static async Task DebeEstarBloqueadoAsync(HttpResponseMessage respuesta)
    {
        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement.GetProperty("detail").GetString()
            .ShouldBe(Bloqueado);
    }

    [Fact]
    public async Task En_revision_no_se_puede_cambiar_el_encabezado_ni_el_responsable_ni_eliminar()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        await DebeEstarBloqueadoAsync(await client.PutAsJsonAsync($"/api/ensambles/pos/{id}/encabezado",
            new { idMotivo = 43, observaciones = "otro", idDestino = Gth }));
        await DebeEstarBloqueadoAsync(await client.GuardarResponsableAsync(id, "7600"));
        await DebeEstarBloqueadoAsync(await client.GuardarResponsableAsync(id, null));
        await DebeEstarBloqueadoAsync(await client.DeleteAsync($"/api/ensambles/pos/{id}"));

        (await ConsultasAplicar.EnsamblePosAsync(Cs, id)).Estado.ShouldBe((byte)2);
        (await ConsultasAplicar.IdResponsableAsync(Cs, id)).ShouldBe(AplicarHttp.IdResponsableValido);
    }

    [Fact]
    public async Task En_revision_no_se_pueden_agregar_editar_ni_eliminar_renglones()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        await DebeEstarBloqueadoAsync(await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/renglones",
            new { idPlatillo = EnsamblePos1052.Pollo, cantidad = 1, opciones = Array.Empty<object>() }));
        await DebeEstarBloqueadoAsync(await client.PutAsJsonAsync($"/api/ensambles/pos/{id}/renglones/1",
            new { idPlatillo = EnsamblePos1052.Pollo, cantidad = 2, opciones = Array.Empty<object>() }));
        await DebeEstarBloqueadoAsync(await client.DeleteAsync($"/api/ensambles/pos/{id}/renglones/1"));
    }

    [Fact]
    public async Task El_ticket_de_un_ensamble_en_revision_sale_con_la_marca_de_sin_aplicar()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{id}/ticket");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var lineas = JsonDocument.Parse(texto).RootElement.GetProperty("lineas").EnumerateArray().Select(l => l.GetString()!).ToList();
        lineas.ShouldContain(l => l.Trim() == "*** EN REVISION - SIN APLICAR ***");
        lineas.ShouldNotContain(l => l.Contains("BORRADOR"));
        lineas.ShouldNotContain(l => l.Contains("TOTAL COSTO"));
    }

    [Fact]
    public async Task La_vista_previa_de_un_ensamble_en_revision_se_calcula_sobre_lo_guardado_e_ignora_el_renglon_en_captura()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        var sola = await client.PostAsync($"/api/ensambles/pos/{id}/vista-previa", null);
        var conCaptura = await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/vista-previa", new
        {
            renglon = new { idPlatillo = EnsamblePos1052.Pollo, cantidad = 50, opciones = Array.Empty<object>() }
        });

        sola.StatusCode.ShouldBe(HttpStatusCode.OK, await sola.Content.ReadAsStringAsync());
        conCaptura.StatusCode.ShouldBe(HttpStatusCode.OK, await conCaptura.Content.ReadAsStringAsync());
        var totalSola = JsonDocument.Parse(await sola.Content.ReadAsStringAsync()).RootElement.GetProperty("montoEnsamblePos").GetRawText();
        var totalCaptura = JsonDocument.Parse(await conCaptura.Content.ReadAsStringAsync()).RootElement.GetProperty("montoEnsamblePos").GetRawText();
        totalCaptura.ShouldBe(totalSola);
    }
}
