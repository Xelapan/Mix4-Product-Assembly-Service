using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>Ticket del ensamble aplicado: <c>GET /api/ensambles/pos/{id}/ticket</c> sobre el 1052 sembrado.</summary>
[Collection("Consultas")]
public class ObtenerTicketTests(ConsultasFixture fixture)
{
    private EscenarioConsultas E => fixture.Escenario;

    [Fact]
    public async Task Ticket_del_1052_trae_ancho_40_y_lineas_dentro_del_ancho()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}/ticket");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var ticket = JsonDocument.Parse(texto).RootElement;
        ticket.GetProperty("ancho").GetInt32().ShouldBe(40);
        var lineas = ticket.GetProperty("lineas").EnumerateArray().Select(l => l.GetString()!).ToList();
        lineas.ShouldNotBeEmpty();
        lineas.ShouldAllBe(l => l.Length <= 40);
        var todo = string.Join('\n', lineas);
        todo.ShouldContain($"ENSAMBLE POS  No. {E.Id1052}");
        todo.ShouldContain("111CAF");
        todo.ShouldContain("GTH");
        todo.ShouldContain("Consumo Personal");
        todo.ShouldContain("Pollo a la Plancha");
        todo.ShouldContain("Guarnicion 1: ");
        todo.ShouldContain(AplicarHttp.NombreResponsableValido);
        todo.ShouldContain(E.Movimientos1052.IdEgreso.ToString());
    }

    [Fact]
    public async Task Ticket_nunca_trae_el_codigo_de_empleado_del_responsable()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}/ticket");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        texto.ShouldNotContain(AplicarHttp.CodigoValido);
    }

    [Fact]
    public async Task Ticket_de_un_ensamble_inexistente_devuelve_404()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync("/api/ensambles/pos/987654/ticket");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Ticket_de_un_borrador_responde_422_porque_solo_se_imprimen_completados_o_aplicados()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1057}/ticket");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        json.GetProperty("detail").GetString().ShouldBe("Solo se pueden imprimir ensambles completados o aplicados.");
    }

    [Fact]
    public async Task Ticket_sin_responsable_responde_422()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1048}/ticket");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        json.GetProperty("detail").GetString().ShouldBe("Solo se pueden imprimir ensambles con responsable asignado.");
    }

    [Fact]
    public async Task Ticket_sin_sesion_devuelve_401()
    {
        using var client = fixture.Cliente(null);

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}/ticket");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Ticket_de_un_ensamble_de_una_bodega_ajena_devuelve_404_como_el_detalle()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.IdParqueCentral}/ticket");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Ticket_lee_el_ancho_de_la_configuracion()
    {
        using var factory = fixture.Factory.WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["Ticket:Ancho"] = "24" })));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}/ticket");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var ticket = JsonDocument.Parse(texto).RootElement;
        ticket.GetProperty("ancho").GetInt32().ShouldBe(24);
        ticket.GetProperty("lineas").EnumerateArray().ShouldAllBe(l => l.GetString()!.Length <= 24);
    }

    [Fact]
    public async Task Ticket_lee_el_encabezado_de_la_configuracion()
    {
        using var factory = fixture.Factory.WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ticket:Encabezado:0"] = "CAFETERIA PRUEBA"
            })));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}/ticket");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        texto.ShouldContain("CAFETERIA PRUEBA");
    }
}
