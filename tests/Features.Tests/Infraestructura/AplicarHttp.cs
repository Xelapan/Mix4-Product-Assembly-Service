using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Features.Tests.Infraestructura;

/// <summary>
/// Recorre el flujo de aplicar con las llamadas reales: la cafetería guarda el responsable y envía a revisión, y un revisor del
/// destino valida (la validación es lo que aplica). El responsable lo siembra con el código de empleado de alta.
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

    public static Task<HttpResponseMessage> GuardarResponsableAsync(this HttpClient client, int idEnsamblePos, string? codigo) =>
        client.PutAsync($"/api/ensambles/pos/{idEnsamblePos}/responsable", Cuerpo(codigo));

    public static Task<HttpResponseMessage> EnviarARevisionAsync(this HttpClient client, int idEnsamblePos) =>
        client.PostAsync($"/api/ensambles/pos/{idEnsamblePos}/enviar-revision", null);

    public static Task<HttpResponseMessage> ValidarAsync(this HttpClient client, int idEnsamblePos) =>
        client.PostAsync($"/api/ensambles/pos/{idEnsamblePos}/validar", null);

    public static Task<HttpResponseMessage> RechazarAsync(this HttpClient client, int idEnsamblePos, string? motivo) =>
        client.PostAsync($"/api/ensambles/pos/{idEnsamblePos}/rechazar", JsonContent.Create(new { motivo }));

    /// <summary>
    /// Aplica el ensamble con el flujo completo. Con <paramref name="codigo"/> (por omisión el de alta) guarda primero al
    /// responsable; con <c>null</c> deja el que ya estuviera guardado. El primer paso que falla devuelve su respuesta.
    /// </summary>
    public static async Task<HttpResponseMessage> AplicarAsync(this HttpClient client, int idEnsamblePos, string? codigo = CodigoValido)
    {
        if (codigo is not null)
        {
            var guardado = await client.GuardarResponsableAsync(idEnsamblePos, codigo);
            if (guardado.StatusCode != HttpStatusCode.NoContent) return guardado;
        }

        var envio = await client.EnviarARevisionAsync(idEnsamblePos);
        if (!envio.IsSuccessStatusCode) return envio;

        return await client.ComoRevisor(c => c.ValidarAsync(idEnsamblePos));
    }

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
