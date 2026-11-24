using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>POST /api/ensambles/pos/{id}/validar</c>: el revisor del destino valida y el ensamble se aplica.</summary>
[Collection("Aplicar")]
public class ValidarEnsamblePosTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Ensamble 1052 de Esperanza hacia el destino, creado por <paramref name="creador"/> y ya En revisión.</summary>
    private async Task<int> EnRevisionAsync(int destino = Gth, string creador = TokenPruebas.UsuarioAId)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, creador, destino);
        var envio = DateTime.Now;
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, envio, envio.Date.AddDays(1).AddHours(18), creador);
        return id;
    }

    private static async Task<string> Detalle(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("detail").GetString()!;

    [Fact]
    public async Task Validar_aplica_con_los_cinco_movimientos_a_nombre_del_revisor_y_guarda_quien_valido()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor(nameIdentifier: "9001"));

        var respuesta = await client.ValidarAsync(id);

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var json = JsonDocument.Parse(texto).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("responsable").GetProperty("nombre").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);
        texto.ShouldNotContain(AplicarHttp.CodigoValido);

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id);
        movimientos.Count.ShouldBe(5);
        movimientos.Single(m => m.IdTipoMov == 23).TotalCosto.ShouldBe(90.27025m);
        movimientos.Single(m => m.IdTipoMov == 22).TotalCosto.ShouldBe(90.27024m);
        movimientos.ShouldAllBe(m => m.IdUsuario == Guid.Parse(TokenPruebas.RevisorId));

        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)1);
        revision.IdUsuarioRevision.ShouldBe(TokenPruebas.RevisorId);
        revision.IdUsuarioMix4Revision.ShouldBe(9001);
        revision.FechaRevision.ShouldNotBeNull();
        revision.AplicadoAutomatico.ShouldBeFalse();
        revision.FechaProximoIntento.ShouldBeNull();
        // Quien envió y cuándo se conservan.
        revision.IdUsuarioEnvio.ShouldBe(TokenPruebas.UsuarioAId);
        revision.FechaEnvio.ShouldNotBeNull();
    }

    [Fact]
    public async Task Validar_con_faltantes_responde_422_con_la_lista_y_el_ensamble_sigue_en_revision()
    {
        var id = await EnRevisionAsync();
        await Siembra1052.FijarExistenciaAsync(Cs, Esperanza, EnsamblePos1052.PanQ050, 0m);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await client.ValidarAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var faltante = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement
            .GetProperty("faltantes").EnumerateArray().Single();
        faltante.GetProperty("idArticulo").GetInt32().ShouldBe(EnsamblePos1052.PanQ050);
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)2);
        revision.IdUsuarioRevision.ShouldBeNull();
    }

    [Fact]
    public async Task Validar_con_el_responsable_guardado_dado_de_baja_responde_422_sin_el_codigo_y_no_escribe_nada()
    {
        var id = await EnRevisionAsync();
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, 98002);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await client.ValidarAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var texto = await respuesta.Content.ReadAsStringAsync();
        texto.ShouldContain("ya no es un empleado de alta");
        texto.ShouldNotContain("7500");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Sin_el_rol_de_revision_responde_403_y_no_escribe_nada()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        (await cafeteria.ValidarAsync(id)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Sin_sesion_responde_401()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = factory.CreateClient();

        (await client.ValidarAsync(id)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Un_destino_no_asignado_o_un_ensamble_inexistente_responde_404()
    {
        var deOtroDestino = await EnRevisionAsync(ParqueCentral);
        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());
        using var soloParque = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloParque());
        var deGth = await EnRevisionAsync();
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        (await soloGth.ValidarAsync(deOtroDestino)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloParque.ValidarAsync(deGth)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloGth.ValidarAsync(987654)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
    }

    [Fact]
    public async Task Quien_creo_el_ensamble_no_puede_validarlo()
    {
        var id = await EnRevisionAsync(creador: TokenPruebas.RevisorId);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await client.ValidarAsync(id);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(respuesta)).ShouldBe("Quien creó el ensamble no puede validarlo ni rechazarlo.");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Validar_un_borrador_o_un_ensamble_ya_aplicado_responde_422()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var borrador = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var aplicado = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        (await client.ValidarAsync(aplicado)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var sobreBorrador = await client.ValidarAsync(borrador);
        var segunda = await client.ValidarAsync(aplicado);

        sobreBorrador.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(sobreBorrador)).ShouldBe("El ensamble no está en revisión: debe enviarse a revisión antes de aplicarse.");
        segunda.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(segunda)).ShouldBe("El ensamble ya fue aplicado.");
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, aplicado)).Count.ShouldBe(5);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, borrador)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Cien_validaciones_en_paralelo_aplican_una_sola_vez_y_las_demas_dicen_que_ya_fue_validado()
    {
        // Pan Q0.50 en 50 alcanza para dos aplicaciones: solo el control de «una aplicación por ensamble» impide la segunda.
        await Siembra1052.ExistenciasEsperanzaAsync(Cs, panQ050: 50.00000m);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var envio = DateTime.Now;
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, envio, envio.Date.AddDays(1).AddHours(18));
        using var factory = new ApiFactoryAplicar(fixture);
        var clientes = Enumerable.Range(0, 100).Select(_ => Cliente(factory, TokenPruebas.GenerarTokenRevisor())).ToList();

        var respuestas = await Task.WhenAll(clientes.Select(c => c.ValidarAsync(id)));

        var codigos = respuestas.GroupBy(r => r.StatusCode).ToDictionary(g => g.Key, g => g.Count());
        var resumen = string.Join(", ", codigos.Select(c => $"{(int)c.Key}: {c.Value}"));
        codigos.GetValueOrDefault(HttpStatusCode.OK).ShouldBe(1, $"códigos obtenidos: {resumen}");
        codigos.GetValueOrDefault(HttpStatusCode.UnprocessableEntity).ShouldBe(99, $"códigos obtenidos: {resumen}");
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).Count.ShouldBe(5);
        (await ConsultasAplicar.ExistenciasAsync(Cs, Esperanza, [EnsamblePos1052.PanQ050]))[EnsamblePos1052.PanQ050].ShouldBe(26.00000m);

        var mensajes = new List<string>();
        foreach (var r in respuestas.Where(r => r.StatusCode == HttpStatusCode.UnprocessableEntity))
            mensajes.Add(await Detalle(r));
        mensajes.ShouldAllBe(m => m == "El ensamble ya fue validado y aplicado." || m == "El ensamble ya fue aplicado.");
    }

    [Fact]
    public async Task Validar_y_rechazar_a_la_vez_deja_un_solo_resultado()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var uno = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var otro = Cliente(factory, TokenPruebas.GenerarTokenRevisor());

        var respuestas = await Task.WhenAll(uno.ValidarAsync(id), otro.RechazarAsync(id, "Faltan las bebidas"));

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id);
        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        if (revision.Estado == 1)
        {
            movimientos.Count.ShouldBe(5);
            revision.MotivoRechazo.ShouldBeNull();
        }
        else
        {
            revision.Estado.ShouldBe((byte)0);
            movimientos.ShouldBeEmpty();
            revision.MotivoRechazo.ShouldBe("Faltan las bebidas");
        }
        respuestas.Count(r => r.IsSuccessStatusCode).ShouldBe(1);
    }
}
