using System.Net;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>El listado expone <c>fechaAplicado</c> para que la pantalla no tenga que pedir el detalle de cada fila.</summary>
[Collection("Consultas")]
public class ListarEnsamblesPosFechaAplicadoTests(ConsultasFixture fixture)
{
    private const string Dia = "fechaInicio=2026-10-26&fechaFin=2026-10-26";

    private async Task<List<JsonElement>> ElementosAsync(string estado)
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var respuesta = await client.GetAsync($"/api/ensambles/pos?{Dia}&estado={estado}");
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var pagina = await respuesta.JsonAsync();
        return [.. pagina.GetProperty("elementos").EnumerateArray()];
    }

    [Fact]
    public async Task Un_ensamble_aplicado_trae_fechaAplicado_con_valor()
    {
        var elementos = await ElementosAsync("Aplicado");

        elementos.ShouldNotBeEmpty();
        foreach (var e in elementos)
            e.GetProperty("fechaAplicado").ValueKind.ShouldBe(JsonValueKind.String);
    }

    [Fact]
    public async Task Un_borrador_trae_fechaAplicado_nula()
    {
        var elementos = await ElementosAsync("Borrador");

        elementos.ShouldNotBeEmpty();
        foreach (var e in elementos)
            e.GetProperty("fechaAplicado").ValueKind.ShouldBe(JsonValueKind.Null);
    }
}
