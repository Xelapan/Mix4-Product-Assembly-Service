using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Features.Tests.Infraestructura;

/// <summary>
/// Recorre el flujo del operario y del revisor con las llamadas reales: la cafetería aplica directamente (con el código del
/// responsable obligatorio) o completa cuando faltan existencias; el revisor audita los ensambles ya aplicados.
/// </summary>
internal static class AplicarHttp
{
    /// <summary>Responsable 98001, entidad de tipo 8 de alta.</summary>
    public const string CodigoValido = "7499";
    public const int IdResponsableValido = 98001;
    public const string NombreResponsableValido = "Responsable Alta";

    /// <summary>Código único del responsable 98007, sin coincidencias accidentales en registros y respuestas.</summary>
    public const string CodigoPrivacidad = "EMP48217";

    /// <summary>DPI de una entidad de tipo 10: ya no identifica a nadie.</summary>
    public const string DpiTipo10 = "2987654321012";

    public static JsonContent Cuerpo(string? codigo = CodigoValido) => JsonContent.Create(new { codigoEmpleado = codigo });

    public static Task<HttpResponseMessage> CompletarAsync(this HttpClient client, int idEnsamblePos, string? codigo = CodigoValido) =>
        client.PostAsync($"/api/ensambles/pos/{idEnsamblePos}/completar", Cuerpo(codigo));

    /// <summary>Aplica el ensamble directamente como operario con el código de responsable indicado.</summary>
    public static Task<HttpResponseMessage> AplicarAsync(this HttpClient client, int idEnsamblePos, string? codigo = CodigoValido) =>
        client.PostAsync($"/api/ensambles/pos/{idEnsamblePos}/aplicar", Cuerpo(codigo));

    /// <summary>Ejecuta la llamada con la sesión del revisor y devuelve la sesión original al cliente.</summary>
    public static async Task<T> ComoRevisor<T>(this HttpClient client, Func<HttpClient, Task<T>> llamada, string? token = null)
    {
        var original = client.DefaultRequestHeaders.Authorization;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token ?? TokenPruebas.GenerarTokenRevisor());
        try
        {
            return await llamada(client);
        }
        finally
        {
            client.DefaultRequestHeaders.Authorization = original;
        }
    }
}
