using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>
/// Auto-aplicación de los ensambles En revisión cuyo plazo venció, con el reloj ajustable. La hora límite es las 18:00 del día
/// siguiente al envío; un intento fallido se repite a las 18:00 del día siguiente, sin límite.
/// </summary>
[Collection("Aplicar")]
public class AutoAplicarEnsamblePosTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime Martes17h59 = new(2026, 11, 24, 17, 59, 0);
    private static readonly DateTime Martes18h = new(2026, 11, 24, 18, 0, 0);
    private static readonly DateTime Miercoles18h = new(2026, 11, 25, 18, 0, 0);
    private static readonly DateTime Jueves18h = new(2026, 11, 26, 18, 0, 0);
    private string Cs => fixture.ConnectionString;

    /// <summary>Los En revisión que dejaron otras pruebas vuelven a borrador: el ciclo procesa todos los vencidos de la base.</summary>
    private async Task NeutralizarPendientesAsync()
    {
        await using var conn = new SqlConnection(Cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("UPDATE dbo.Pro_EnsambleCaf SET Estado = 0, FechaProximoIntento = NULL WHERE Estado = 2;", conn);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>1052 de Esperanza hacia GTH, enviado el lunes 09:00 y con plazo hasta <paramref name="vence"/>.</summary>
    private async Task<int> EnRevisionAsync(DateTime vence, int destino = Gth)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, vence.AddDays(-1).Date.AddHours(9), vence);
        return id;
    }

    private static AutoAplicacionWorker Worker(ApiFactoryReloj factory) => factory.Services.GetRequiredService<AutoAplicacionWorker>();

    [Fact]
    public async Task Antes_de_la_hora_limite_no_se_aplica()
    {
        await NeutralizarPendientesAsync();
        var id = await EnRevisionAsync(Martes18h);
        var reloj = new RelojAjustable(Martes17h59);
        using var factory = new ApiFactoryReloj(fixture, reloj);

        var aplicados = await Worker(factory).EjecutarCicloAsync(CancellationToken.None);

        aplicados.ShouldBe(0);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_la_hora_limite_se_aplica_con_los_cinco_movimientos_a_nombre_del_usuario_de_sistema()
    {
        await NeutralizarPendientesAsync();
        var id = await EnRevisionAsync(Martes18h);
        var reloj = new RelojAjustable(Martes18h);
        using var factory = new ApiFactoryReloj(fixture, reloj);

        var aplicados = await Worker(factory).EjecutarCicloAsync(CancellationToken.None);

        aplicados.ShouldBe(1);
        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)1);
        revision.AplicadoAutomatico.ShouldBeTrue();
        revision.IdUsuarioRevision.ShouldBe(TokenPruebas.UsuarioSistemaId);
        revision.FechaRevision.ShouldBe(Martes18h);
        revision.FechaProximoIntento.ShouldBeNull();
        revision.IdUsuarioEnvio.ShouldBe(TokenPruebas.UsuarioAId);

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id);
        movimientos.Count.ShouldBe(5);
        movimientos.ShouldAllBe(m => m.IdUsuario == Guid.Parse(TokenPruebas.UsuarioSistemaId));
        movimientos.Single(m => m.IdTipoMov == 23).TotalCosto.ShouldBe(90.27025m);
        movimientos.Single(m => m.IdTipoMov == 22).TotalCosto.ShouldBe(90.27024m);
        // Quien venía de la cafetería: la observación lleva al responsable por nombre, nunca su código.
        movimientos.ShouldAllBe(m => m.Observaciones.Contains(AplicarHttp.NombreResponsableValido) && !m.Observaciones.Contains(AplicarHttp.CodigoValido));
    }

    [Fact]
    public async Task El_detalle_de_un_auto_aplicado_muestra_Sistema_y_que_fue_automatico()
    {
        await NeutralizarPendientesAsync();
        var id = await EnRevisionAsync(Martes18h);
        var reloj = new RelojAjustable(Martes18h);
        using var factory = new ApiFactoryReloj(fixture, reloj);
        await Worker(factory).EjecutarCicloAsync(CancellationToken.None);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{id}");

        var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("aplicadoAutomatico").GetBoolean().ShouldBeTrue();
        json.GetProperty("usuarioRevision").GetString().ShouldBe("Sistema");
        json.GetProperty("fechaRevision").GetDateTime().ShouldBe(Martes18h);
    }

    [Fact]
    public async Task Con_faltantes_no_se_aplica_se_pospone_un_dia_y_se_reintenta_sin_limite_hasta_que_alcance()
    {
        await NeutralizarPendientesAsync();
        var id = await EnRevisionAsync(Martes18h);
        await Siembra1052.FijarExistenciaAsync(Cs, Esperanza, EnsamblePos1052.PanQ050, 0m);
        var reloj = new RelojAjustable(Martes18h);
        using var factory = new ApiFactoryReloj(fixture, reloj);
        var worker = Worker(factory);

        // Primer intento: faltante; queda En revisión y el siguiente intento es el miércoles a las 18:00.
        (await worker.EjecutarCicloAsync(CancellationToken.None)).ShouldBe(0);
        var tras1 = await ConsultasAplicar.RevisionAsync(Cs, id);
        tras1.Estado.ShouldBe((byte)2);
        tras1.FechaProximoIntento.ShouldBe(Miercoles18h);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).ShouldBeEmpty();

        // Cinco minutos después ya no es su hora: no se vuelve a intentar.
        reloj.FijarEnGuatemala(Martes18h.AddMinutes(5));
        (await worker.EjecutarCicloAsync(CancellationToken.None)).ShouldBe(0);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).FechaProximoIntento.ShouldBe(Miercoles18h);

        // Segundo intento, otro faltante: se pospone otro día. Sin límite de intentos.
        reloj.FijarEnGuatemala(Miercoles18h);
        (await worker.EjecutarCicloAsync(CancellationToken.None)).ShouldBe(0);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).FechaProximoIntento.ShouldBe(Jueves18h);

        // Tercer intento con existencia: se aplica.
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        reloj.FijarEnGuatemala(Jueves18h);
        (await worker.EjecutarCicloAsync(CancellationToken.None)).ShouldBe(1);
        var final = await ConsultasAplicar.RevisionAsync(Cs, id);
        final.Estado.ShouldBe((byte)1);
        final.AplicadoAutomatico.ShouldBeTrue();
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).Count.ShouldBe(5);
    }

    [Fact]
    public async Task Con_el_responsable_dado_de_baja_se_pospone_y_no_se_escribe_nada()
    {
        await NeutralizarPendientesAsync();
        var id = await EnRevisionAsync(Martes18h);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, 98002);
        var reloj = new RelojAjustable(Martes18h);
        using var factory = new ApiFactoryReloj(fixture, reloj);
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        (await Worker(factory).EjecutarCicloAsync(CancellationToken.None)).ShouldBe(0);

        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)2);
        revision.FechaProximoIntento.ShouldBe(Miercoles18h);
    }

    [Fact]
    public async Task Con_un_destino_que_dejo_de_ser_valido_se_pospone_para_que_el_revisor_lo_rechace()
    {
        await NeutralizarPendientesAsync();
        var id = await EnRevisionAsync(Martes18h);
        var reloj = new RelojAjustable(Martes18h);
        // Sin destinos permitidos en la configuración: el destino ya no es válido.
        using var factory = new ApiFactoryReloj(fixture, reloj, entidades: new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "5",
            ["Destinos:TiposEntidad"] = "",
            ["Destinos:Entidades"] = ""
        });

        (await Worker(factory).EjecutarCicloAsync(CancellationToken.None)).ShouldBe(0);

        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)2);
        revision.FechaProximoIntento.ShouldBe(Miercoles18h);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Un_ensamble_que_ya_no_esta_en_revision_no_se_toca()
    {
        await NeutralizarPendientesAsync();
        var rechazado = await EnRevisionAsync(Martes18h);
        var aplicado = await EnRevisionAsync(Martes18h);
        await ConsultasAplicar.FijarEstadoAsync(Cs, rechazado, 0);
        await ConsultasAplicar.FijarEstadoAsync(Cs, aplicado, 1);
        var reloj = new RelojAjustable(Martes18h);
        using var factory = new ApiFactoryReloj(fixture, reloj);

        (await Worker(factory).EjecutarCicloAsync(CancellationToken.None)).ShouldBe(0);

        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, rechazado)).ShouldBeEmpty();
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, aplicado)).ShouldBeEmpty();
        (await ConsultasAplicar.RevisionAsync(Cs, rechazado)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Rechazado_y_reenviado_la_hora_limite_se_cuenta_desde_el_nuevo_envio()
    {
        await NeutralizarPendientesAsync();
        var id = await EnRevisionAsync(Martes18h);
        var reloj = new RelojAjustable(new DateTime(2026, 11, 24, 9, 0, 0));
        using var factory = new ApiFactoryReloj(fixture, reloj);
        using var revisor = factory.CreateClient();
        revisor.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenRevisor());
        using var cafeteria = factory.CreateClient();
        cafeteria.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
        (await revisor.RechazarAsync(id, "Corrija las cantidades")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // La cafetería corrige y reenvía el martes a las 20:00: el plazo es el miércoles a las 18:00.
        reloj.FijarEnGuatemala(new DateTime(2026, 11, 24, 20, 0, 0));
        (await cafeteria.EnviarARevisionAsync(id)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.FechaEnvio.ShouldBe(new DateTime(2026, 11, 24, 20, 0, 0));
        revision.FechaProximoIntento.ShouldBe(Miercoles18h);
        revision.MotivoRechazo.ShouldBeNull();
    }

    [Theory]
    [InlineData("18:00", 9, 18)]    // por omisión
    [InlineData("07:30", 7, 30)]
    [InlineData("6:15", 6, 15)]
    public async Task La_hora_limite_sale_de_la_variable_de_entorno_en_formato_de_24_horas(string valor, int hora, int minuto)
    {
        await NeutralizarPendientesAsync();
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, AplicarHttp.IdResponsableValido);
        var reloj = new RelojAjustable(new DateTime(2026, 11, 23, 9, 0, 0));
        using var factory = new ApiFactoryReloj(fixture, reloj, new Dictionary<string, string?> { ["EnsamblePos:AutoAplicacion:HoraLimite"] = valor });
        using var cafeteria = factory.CreateClient();
        cafeteria.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());

        (await cafeteria.EnviarARevisionAsync(id)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var esperado = valor == "18:00" ? new DateTime(2026, 11, 24, 18, 0, 0) : new DateTime(2026, 11, 24, hora, minuto, 0);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).FechaProximoIntento.ShouldBe(esperado);
    }
}
