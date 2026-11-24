using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>POST /api/ensambles/pos/{id}/enviar-revision</c>: la cafetería envía el borrador al destino.</summary>
[Collection("Aplicar")]
public class EnviarARevisionTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string? token)
    {
        var client = factory.CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Borrador 1052 de Esperanza hacia GTH con el responsable 98001 ya guardado.</summary>
    private async Task<int> BorradorCompletoAsync(bool conResponsable = true, int? destino = Gth, bool conRenglones = true)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino, conRenglones);
        if (conResponsable)
            await ConsultasAplicar.AsignarResponsableAsync(Cs, id, AplicarHttp.IdResponsableValido);
        return id;
    }

    private static async Task<string> Detalle(HttpResponseMessage r) =>
        (JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("detail").GetString())!;

    [Fact]
    public async Task Enviar_un_borrador_completo_responde_204_y_lo_deja_en_revision_con_quien_envio_y_el_plazo()
    {
        var id = await BorradorCompletoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA(nameIdentifier: "3096"));

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NoContent, await respuesta.Content.ReadAsStringAsync());
        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)2);
        revision.IdUsuarioEnvio.ShouldBe(TokenPruebas.UsuarioAId);
        revision.IdUsuarioMix4Envio.ShouldBe(3096);
        revision.FechaEnvio.ShouldNotBeNull();
        // Vence a las 18:00 (hora límite por defecto) del día siguiente al envío.
        revision.FechaProximoIntento.ShouldBe(revision.FechaEnvio!.Value.Date.AddDays(1).AddHours(18));
        revision.IdUsuarioRevision.ShouldBeNull();
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Enviar_con_faltantes_de_existencia_procede_porque_la_existencia_se_verifica_al_validar()
    {
        var id = await BorradorCompletoAsync();
        await Siembra1052.FijarExistenciaAsync(Cs, Esperanza, EnsamblePos1052.PanQ050, 0m);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NoContent, await respuesta.Content.ReadAsStringAsync());
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Enviar_sin_responsable_responde_422_y_sigue_en_borrador()
    {
        var id = await BorradorCompletoAsync(conResponsable: false);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(respuesta)).ShouldBe("Debe indicar el responsable para enviar a revisión.");
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Enviar_con_el_responsable_guardado_dado_de_baja_responde_422_sin_el_codigo()
    {
        var id = await BorradorCompletoAsync(conResponsable: false);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, 98002);   // empleado dado de baja
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var texto = await respuesta.Content.ReadAsStringAsync();
        texto.ShouldContain("ya no es un empleado de alta");
        texto.ShouldNotContain("7500");
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Enviar_sin_renglones_responde_422_y_sigue_en_borrador()
    {
        var id = await BorradorCompletoAsync(conRenglones: false);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Enviar_sin_destino_responde_422_y_sigue_en_borrador()
    {
        var id = await BorradorCompletoAsync(destino: null);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(respuesta)).ShouldBe("Debe elegir la bodega destino para aplicar.");
    }

    [Fact]
    public async Task Enviar_sin_motivo_responde_422_y_sigue_en_borrador()
    {
        var id = await BorradorCompletoAsync();
        await Siembra1052.QuitarMotivoAsync(Cs, id);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(respuesta)).ShouldBe("Debe elegir el motivo para aplicar.");
    }

    [Fact]
    public async Task Enviar_con_un_item_en_error_de_configuracion_responde_422_con_el_motivo()
    {
        var id = await BorradorCompletoAsync();
        using var factory = new ApiFactoryAplicar(fixture, reemplazosFormulas: new Dictionary<int, FormulacionArticulo>
        {
            [EnsamblePos1052.Pollo] = new(FormulasAutorizadas: 2, Insumos: []),
        });
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(respuesta)).ShouldContain("el artículo Pollo a la Plancha tiene 2 fórmulas autorizadas");
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Enviar_con_el_costo_descuadrado_responde_422_con_el_motivo()
    {
        const int insumoSintetico = 80050;
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        await Siembra1052.FijarExistenciaAsync(Cs, Esperanza, insumoSintetico, 100.00000m);
        var id = await Siembra1052.EnsambleSoloPolloAsync(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, AplicarHttp.IdResponsableValido);
        using var factory = new ApiFactoryAplicar(fixture, reemplazosFormulas: new Dictionary<int, FormulacionArticulo>
        {
            [EnsamblePos1052.Pollo] = Fabrica.Formula(Fabrica.Insumo(insumoSintetico, "insumo sintetico", 0.00001m, 3.00000m)),
        });
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.EnviarARevisionAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(respuesta)).ShouldContain("el costo formulado no cuadra con las materias primas");
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Enviar_dos_veces_rechaza_la_segunda_porque_ya_esta_en_revision()
    {
        var id = await BorradorCompletoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        (await client.EnviarARevisionAsync(id)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var segunda = await client.EnviarARevisionAsync(id);

        segunda.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(segunda)).ShouldBe("El ensamble ya está en revisión.");
    }

    [Fact]
    public async Task Enviar_un_ensamble_eliminado_o_inexistente_responde_404()
    {
        var id = await BorradorCompletoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        (await client.DeleteAsync($"/api/ensambles/pos/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.EnviarARevisionAsync(id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.EnviarARevisionAsync(987654)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Enviar_un_ensamble_de_otra_bodega_responde_404_y_sin_sesion_401()
    {
        var id = await BorradorCompletoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var otraBodega = Cliente(factory, TokenPruebas.GenerarTokenUsuarioB());
        using var sinSesion = Cliente(factory, null);

        (await otraBodega.EnviarARevisionAsync(id)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await sinSesion.EnviarARevisionAsync(id)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task La_cafeteria_ya_no_puede_aplicar_directamente()
    {
        var id = await BorradorCompletoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.PostAsync($"/api/ensambles/pos/{id}/aplicar", AplicarHttp.Cuerpo());

        respuesta.StatusCode.ShouldBeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, id)).Estado.ShouldBe((byte)0);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).ShouldBeEmpty();
    }
}
