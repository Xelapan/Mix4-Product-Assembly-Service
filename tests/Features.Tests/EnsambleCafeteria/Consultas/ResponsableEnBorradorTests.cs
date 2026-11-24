using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>Cada prueba elimina su borrador al terminar para no alterar los conteos de las demás pruebas de consultas. El responsable guardado en un borrador se ve por nombre en el detalle y en el listado, sin el código de empleado.</summary>
[Collection("Consultas")]
public class ResponsableEnBorradorTests(ConsultasFixture fixture)
{
    private async Task<int> CrearBorradorConResponsableAsync(HttpClient client)
    {
        var respuesta = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59, codigoEmpleado = "7499" });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();
    }

    [Fact]
    public async Task El_detalle_de_un_borrador_muestra_el_nombre_y_el_id_del_responsable()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearBorradorConResponsableAsync(client);
        try
        {
            var respuesta = await client.GetAsync($"/api/ensambles/pos/{id}");

            var texto = await respuesta.Content.ReadAsStringAsync();
            respuesta.EnsureSuccessStatusCode();
            var detalle = JsonDocument.Parse(texto).RootElement;
            detalle.GetProperty("responsable").GetString().ShouldBe("Responsable Alta");
            detalle.GetProperty("idResponsable").GetInt32().ShouldBe(98001);
            texto.ShouldNotContain("7499");
        }
        finally
        {
            await client.DeleteAsync($"/api/ensambles/pos/{id}");
        }
    }

    [Fact]
    public async Task El_listado_muestra_el_responsable_de_un_borrador()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearBorradorConResponsableAsync(client);
        try
        {
            var respuesta = await client.GetAsync(
                $"/api/ensambles/pos?fechaInicio=2000-01-01&fechaFin=2100-01-01&idEnsamblePos={id}");

            var texto = await respuesta.Content.ReadAsStringAsync();
            respuesta.EnsureSuccessStatusCode();
            var lista = JsonDocument.Parse(texto).RootElement;
            lista.GetProperty("elementos")[0].GetProperty("responsable").GetString().ShouldBe("Responsable Alta");
            texto.ShouldNotContain("7499");
        }
        finally
        {
            await client.DeleteAsync($"/api/ensambles/pos/{id}");
        }
    }
}
