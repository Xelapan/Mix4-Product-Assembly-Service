using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>Un ensamble Completado no se edita ni se elimina; su ticket, su vista previa y su aplicación siguen disponibles.</summary>
[Collection("Aplicar")]
public class EnRevisionBloqueaTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private const string Bloqueado = "El ensamble está completado y no se puede modificar.";
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
        return client;
    }

    private async Task<int> CompletadoAsync()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, AplicarHttp.IdResponsableValido);
        await ConsultasAplicar.FijarEstadoAsync(Cs, id, 3);
        return id;
    }

    private static async Task DebeEstarBloqueadoAsync(HttpResponseMessage respuesta)
    {
        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement.GetProperty("detail").GetString()
            .ShouldBe(Bloqueado);
    }

    [Fact]
    public async Task Completado_no_se_puede_cambiar_el_encabezado_ni_eliminar()
    {
        var id = await CompletadoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        await DebeEstarBloqueadoAsync(await client.PutAsJsonAsync($"/api/ensambles/pos/{id}/encabezado",
            new { idMotivo = 43, observaciones = "otro", idDestino = Gth }));
        var eliminar = await client.DeleteAsync($"/api/ensambles/pos/{id}");
        eliminar.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        JsonDocument.Parse(await eliminar.Content.ReadAsStringAsync()).RootElement.GetProperty("detail").GetString()
            .ShouldBe("El ensamble está completado y no se puede eliminar.");

        (await ConsultasAplicar.EnsamblePosAsync(Cs, id)).Estado.ShouldBe((byte)3);
    }

    [Fact]
    public async Task Completado_no_se_pueden_agregar_editar_ni_eliminar_renglones()
    {
        var id = await CompletadoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        await DebeEstarBloqueadoAsync(await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/renglones",
            new { idPlatillo = EnsamblePos1052.Pollo, cantidad = 1, opciones = Array.Empty<object>() }));
        await DebeEstarBloqueadoAsync(await client.PutAsJsonAsync($"/api/ensambles/pos/{id}/renglones/1",
            new { idPlatillo = EnsamblePos1052.Pollo, cantidad = 2, opciones = Array.Empty<object>() }));
        await DebeEstarBloqueadoAsync(await client.DeleteAsync($"/api/ensambles/pos/{id}/renglones/1"));
    }

    [Fact]
    public async Task El_ticket_de_un_ensamble_completado_sale_con_la_marca_de_sin_aplicar()
    {
        var id = await CompletadoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{id}/ticket");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var lineas = JsonDocument.Parse(texto).RootElement.GetProperty("lineas").EnumerateArray().Select(l => l.GetString()!).ToList();
        lineas.ShouldContain(l => l.Trim() == "*** COMPLETADO - SIN APLICAR ***");
        lineas.ShouldNotContain(l => l.Contains("BORRADOR"));
        lineas.ShouldNotContain(l => l.Contains("TOTAL COSTO"));
    }

    [Fact]
    public async Task La_vista_previa_de_un_ensamble_completado_se_calcula_sobre_lo_guardado_e_ignora_el_renglon_en_captura()
    {
        var id = await CompletadoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory);

        var sola = await client.PostAsync($"/api/ensambles/pos/{id}/vista-previa", null);
        var conCaptura = await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/vista-previa", new
        {
            renglonEnCaptura = new { idPlatillo = EnsamblePos1052.Pollo, cantidad = 99, opciones = Array.Empty<object>() }
        });

        sola.StatusCode.ShouldBe(HttpStatusCode.OK);
        conCaptura.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await conCaptura.Content.ReadAsStringAsync()).ShouldBe(await sola.Content.ReadAsStringAsync());
    }
}
