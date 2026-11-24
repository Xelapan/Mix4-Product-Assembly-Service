using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Features.Tests.EnsambleCafeteria;

/// <summary>
/// Prueba manual de rendimiento: aplicar un ensamble de 20 renglones debe responder en menos de 3 s. Corre solo
/// contra el contenedor de Testcontainers (nunca MIXJulio). Se ejecuta a pedido:
/// <c>dotnet test --filter "Category=Manual&amp;FullyQualifiedName~AplicarEnsamblePosRendimientoTests"</c>.
/// </summary>
/// <remarks>
/// Los 20 renglones son los 3 del 1052 más 17 platillos sintéticos sin fórmula (×1, ids desde 90001) con catálogo
/// sintético: los dobles de fórmulas son fijos por artículo, así que repetir renglones del 1052 con otras cantidades no
/// cuadraría con ellos. Antes de medir se aplica un ensamble del 1052 de calentamiento (JIT, caché de EF y conexiones).
/// </remarks>
[Collection("Aplicar")]
[Trait("Category", "Manual")]
public class AplicarEnsamblePosRendimientoTests(BaseDatos004Fixture fixture, ITestOutputHelper salida)
{
    private const int Esperanza = 59, Gth = 70373;

    [Fact]
    public async Task Aplicar_un_ensamble_de_20_renglones_responde_en_menos_de_3_segundos()
    {
        var cs = fixture.ConnectionString;
        await Siembra1052.ExistenciasEsperanzaAsync(cs);
        var calentamiento = await Siembra1052.EnsamblePos1052Async(cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var idEnsamblePos = await Siembra1052.EnsamblePos20RenglonesAsync(cs, Esperanza, TokenPruebas.UsuarioAId, Gth);

        using var factory = new ApiFactoryAplicar(fixture, reemplazosCatalogo: Siembra1052.CatalogoPlatillosSinteticos());
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());

        // Calentamiento: aplica el 1052 y se vuelve a sembrar para que las existencias alcancen para el ensamble medido.
        var respuestaCalentamiento = await client.AplicarAsync(calentamiento);
        respuestaCalentamiento.StatusCode.ShouldBe(HttpStatusCode.OK, await respuestaCalentamiento.Content.ReadAsStringAsync());
        await Siembra1052.ExistenciasEsperanzaAsync(cs);

        var reloj = Stopwatch.StartNew();
        var respuesta = await client.AplicarAsync(idEnsamblePos);
        reloj.Stop();

        salida.WriteLine($"Aplicar 20 renglones (3 del 1052 + 17 sin fórmula): {reloj.ElapsedMilliseconds} ms");
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        reloj.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(3));
    }
}
