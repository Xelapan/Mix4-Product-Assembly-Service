using System.Net;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// Seguridad de las consultas. Usuario A: solo la bodega 59. Bodega no
/// asignada → 403; ensamble de una bodega ajena → 404 (invisible); sin sesión → 401; ninguna consulta escribe.
/// </summary>
[Collection("Consultas")]
public class SeguridadConsultasTests(ConsultasFixture fixture)
{
    private const string Dia = "fechaInicio=2026-10-26&fechaFin=2026-10-26";

    private EscenarioConsultas E => fixture.Escenario;

    [Fact]
    public async Task Listado_con_una_bodega_no_asignada_devuelve_403()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos?{Dia}&bodegas=269");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Forbidden, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Listado_con_una_bodega_asignada_y_otra_no_devuelve_403()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos?{Dia}&bodegas=59&bodegas=269");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Forbidden, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Detalle_de_un_ensamble_de_269_con_el_usuario_A_devuelve_404()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.IdParqueCentral}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Materias_primas_de_un_ensamble_de_269_con_el_usuario_A_devuelve_404()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.IdParqueCentral}/materias-primas");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Listado_sin_bodegas_nunca_incluye_ensambles_de_269()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos?{Dia}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var pagina = await respuesta.JsonAsync();
        pagina.GetProperty("elementos").EnumerateArray()
            .Select(e => e.GetProperty("idBodega").GetInt32())
            .ShouldAllBe(b => b == 59);
        pagina.GetProperty("elementos").EnumerateArray()
            .Select(e => e.GetProperty("idEnsamblePos").GetInt32())
            .ShouldNotContain(E.IdParqueCentral);
    }

    [Theory]
    [InlineData("/api/ensambles/pos?" + Dia)]
    [InlineData("/api/ensambles/pos/1")]
    [InlineData("/api/ensambles/pos/1/materias-primas")]
    public async Task Sin_token_las_tres_rutas_devuelven_401(string ruta)
    {
        using var client = fixture.Cliente(null);

        var respuesta = await client.GetAsync(ruta);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Las_consultas_no_escriben_nada_la_suma_de_verificacion_no_cambia()
    {
        using var clienteA = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        using var clienteB = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioB());

        var sinEscrituras = await ConsultasSql.SinEscriturasAsync(fixture.ConnectionString, async () =>
        {
            foreach (var ruta in new[]
                     {
                         $"/api/ensambles/pos?{Dia}",
                         $"/api/ensambles/pos?{Dia}&estado=Borrador&idDestino=70373&idMotivo=43",
                         $"/api/ensambles/pos/{E.Id1052}",
                         $"/api/ensambles/pos/{E.Id1057}",
                         $"/api/ensambles/pos/{E.Id1052}/materias-primas",
                         $"/api/ensambles/pos/{E.Id1057}/materias-primas",
                         $"/api/ensambles/pos/{E.IdParqueCentral}",
                     })
                (await clienteA.GetAsync(ruta)).Dispose();

            (await clienteB.GetAsync($"/api/ensambles/pos?{Dia}")).Dispose();
        });

        sinEscrituras.ShouldBeTrue("Alguna consulta modificó filas de las tablas verificadas.");
    }
}
