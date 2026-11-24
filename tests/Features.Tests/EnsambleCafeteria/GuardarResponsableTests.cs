using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

public class GuardarResponsableTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public GuardarResponsableTests(BaseDatosFixture fixture)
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

    private static async Task<int> CrearAsync(HttpClient client, int idBodega, string? codigo = null)
    {
        var respuesta = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega, codigoEmpleado = codigo });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();
    }

    private static Task<HttpResponseMessage> GuardarAsync(HttpClient client, int id, string? codigo) =>
        client.PutAsJsonAsync($"/api/ensambles/pos/{id}/responsable", new { codigoEmpleado = codigo });

    private Task<int?> IdResponsableAsync(int id) => ConsultasAplicar.IdResponsableAsync(_fixture.ConnectionString, id);

    [Fact]
    public async Task Guardar_un_codigo_valido_devuelve_204_y_guarda_el_id_de_la_entidad()
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearAsync(client, 59);

        var respuesta = await GuardarAsync(client, id, " 7499 ");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NoContent, await respuesta.Content.ReadAsStringAsync());
        (await IdResponsableAsync(id)).ShouldBe(98001);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Guardar_un_codigo_nulo_vacio_o_en_blanco_quita_al_responsable(string? codigo)
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearAsync(client, 59, "7499");
        (await IdResponsableAsync(id)).ShouldBe(98001);

        var respuesta = await GuardarAsync(client, id, codigo);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NoContent, await respuesta.Content.ReadAsStringAsync());
        (await IdResponsableAsync(id)).ShouldBeNull();
    }

    [Fact]
    public async Task Un_codigo_inexistente_responde_422_y_conserva_al_responsable_anterior()
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearAsync(client, 59, "7499");

        var respuesta = await GuardarAsync(client, id, "9999999999999");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await respuesta.Content.ReadAsStringAsync()).ShouldNotContain("9999999999999");
        (await IdResponsableAsync(id)).ShouldBe(98001);
    }

    [Theory]
    [InlineData("7500")]                // de baja
    [InlineData("7501")]                // de otro tipo
    [InlineData(AplicarHttp.DpiTipo10)] // DPI del tipo 10
    public async Task Un_codigo_que_no_es_de_un_empleado_de_alta_responde_422(string codigo)
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearAsync(client, 59);

        var respuesta = await GuardarAsync(client, id, codigo);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await IdResponsableAsync(id)).ShouldBeNull();
    }

    [Fact]
    public async Task Un_codigo_de_mas_de_50_caracteres_responde_400()
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearAsync(client, 59);

        var respuesta = await GuardarAsync(client, id, new string('7', 51));

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_ensamble_aplicado_no_cambia_de_responsable_y_responde_422()
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var id = await CrearAsync(client, 59, "7499");
        await using (var conn = new Microsoft.Data.SqlClient.SqlConnection(_fixture.ConnectionString))
        {
            await conn.OpenAsync();
            await new Microsoft.Data.SqlClient.SqlCommand($"UPDATE dbo.Pro_EnsambleCaf SET Estado = 1 WHERE IdDocumento = {id};", conn)
                .ExecuteNonQueryAsync();
        }

        var respuesta = await GuardarAsync(client, id, "7600");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await IdResponsableAsync(id)).ShouldBe(98001);
    }

    [Fact]
    public async Task Un_ensamble_de_otra_bodega_responde_404()
    {
        var id = await CrearAsync(Cliente(TokenPruebas.GenerarTokenUsuarioB()), 269);

        var respuesta = await GuardarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), id, "7499");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Un_ensamble_inexistente_responde_404()
    {
        var respuesta = await GuardarAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), 99999999, "7499");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Sin_sesion_responde_401()
    {
        var id = await CrearAsync(Cliente(TokenPruebas.GenerarTokenUsuarioA()), 59);

        var respuesta = await GuardarAsync(Cliente(null), id, "7499");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Crear_con_un_codigo_valido_nace_con_ese_responsable()
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var id = await CrearAsync(client, 59, "7499");

        (await IdResponsableAsync(id)).ShouldBe(98001);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Crear_sin_codigo_o_en_blanco_nace_sin_responsable(string? codigo)
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var id = await CrearAsync(client, 59, codigo);

        (await IdResponsableAsync(id)).ShouldBeNull();
    }

    [Fact]
    public async Task Crear_con_un_codigo_invalido_responde_422_y_no_crea_nada()
    {
        var client = Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var antes = await ContarAsync();

        var respuesta = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59, codigoEmpleado = "9999999999999" });

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await ContarAsync()).ShouldBe(antes);
    }

    private async Task<int> ContarAsync()
    {
        await using var conn = new Microsoft.Data.SqlClient.SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        return (int)(await new Microsoft.Data.SqlClient.SqlCommand("SELECT COUNT(*) FROM dbo.Pro_EnsambleCaf;", conn).ExecuteScalarAsync())!;
    }
}
