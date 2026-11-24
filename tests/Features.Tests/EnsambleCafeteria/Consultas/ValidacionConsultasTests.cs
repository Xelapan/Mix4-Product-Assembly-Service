using System.Net;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// Validación de forma de los filtros de las consultas: todo lo que no
/// cumple devuelve 400 antes de tocar la base.
/// </summary>
[Collection("Consultas")]
public class ValidacionConsultasTests(ConsultasFixture fixture)
{
    private const string Dia = "fechaInicio=2026-10-26&fechaFin=2026-10-26";

    [Theory]
    [InlineData("fechaFin=2026-10-26")]                                         // falta fechaInicio
    [InlineData("fechaInicio=2026-10-26")]                                      // falta fechaFin
    [InlineData("fechaInicio=2026-10-27&fechaFin=2026-10-26")]                  // inicio > fin
    [InlineData(Dia + "&tamano=0")]
    [InlineData(Dia + "&tamano=101")]
    [InlineData(Dia + "&pagina=0")]
    [InlineData(Dia + "&costoMin=10&costoMax=5")]
    [InlineData(Dia + "&renglonesMin=5&renglonesMax=2")]
    [InlineData(Dia + "&estado=Otro")]
    [InlineData(Dia + "&idUsuarioMix3=no-es-un-guid")]
    [InlineData(Dia + "&bodegas=0")]
    public async Task Listado_con_filtros_de_forma_invalida_devuelve_400(string consulta)
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos?{consulta}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/api/ensambles/pos/0")]
    [InlineData("/api/ensambles/pos/0/materias-primas")]
    public async Task Detalle_y_materias_primas_con_id_cero_devuelven_400(string ruta)
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync(ruta);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }
}
