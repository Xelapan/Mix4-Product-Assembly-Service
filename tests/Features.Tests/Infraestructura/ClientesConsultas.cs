using System.Net.Http.Headers;
using System.Text.Json;

namespace Features.Tests.Infraestructura;

/// <summary>Atajos de las pruebas de consulta: cliente autenticado sobre la fábrica compartida y lectura de JSON.</summary>
internal static class ClientesConsultas
{
    public static HttpClient Cliente(this ConsultasFixture fixture, string? token)
    {
        var client = fixture.Factory.CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<JsonElement> JsonAsync(this HttpResponseMessage respuesta) =>
        JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
}
