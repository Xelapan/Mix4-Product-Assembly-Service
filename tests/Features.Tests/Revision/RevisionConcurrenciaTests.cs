using System.Net;
using System.Net.Http.Headers;
using Features.Tests.Infraestructura;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>Validar, rechazar y la auto-aplicación a la vez: cuenta quien llegó primero y nunca se duplican los movimientos.</summary>
[Collection("Aplicar")]
public class RevisionConcurrenciaTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime Martes18h = new(2026, 11, 24, 18, 0, 0);
    private string Cs => fixture.ConnectionString;

    private async Task NeutralizarPendientesAsync()
    {
        await using var conn = new SqlConnection(Cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("UPDATE dbo.Pro_EnsambleCaf SET Estado = 0, FechaProximoIntento = NULL WHERE Estado = 2;", conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<int> VencidoAsync()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs, panQ050: 100.00000m);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, Martes18h.AddDays(-1), Martes18h);
        return id;
    }

    [Fact]
    public async Task Validar_y_auto_aplicar_a_la_vez_dejan_un_solo_juego_de_movimientos()
    {
        await NeutralizarPendientesAsync();
        var reloj = new RelojAjustable(Martes18h);
        using var factory = new ApiFactoryReloj(fixture, reloj);
        var worker = factory.Services.GetRequiredService<AutoAplicacionWorker>();

        for (var i = 0; i < 5; i++)
        {
            var id = await VencidoAsync();
            using var revisor = factory.CreateClient();
            revisor.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenRevisor());

            var tareaWorker = Task.Run(() => worker.EjecutarCicloAsync(CancellationToken.None));
            var tareaRevisor = revisor.ValidarAsync(id);
            await Task.WhenAll(tareaWorker, tareaRevisor);

            var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
            revision.Estado.ShouldBe((byte)1, $"iteración {i}");
            (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).Count.ShouldBe(5, $"iteración {i}");
            var codigo = (await tareaRevisor).StatusCode;
            codigo.ShouldBeOneOf(HttpStatusCode.OK, HttpStatusCode.UnprocessableEntity);
            // El que llegó primero cuenta: o validó el revisor o aplicó el sistema, nunca los dos.
            (revision.AplicadoAutomatico == (codigo == HttpStatusCode.UnprocessableEntity)).ShouldBeTrue($"iteración {i}");
        }
    }

    [Fact]
    public async Task Posponer_no_pisa_un_ensamble_ya_aplicado_ni_uno_rechazado()
    {
        await NeutralizarPendientesAsync();
        var aplicado = await VencidoAsync();
        var rechazado = await VencidoAsync();
        var reloj = new RelojAjustable(Martes18h);
        using var factory = new ApiFactoryReloj(fixture, reloj);
        using var revisor = factory.CreateClient();
        revisor.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenRevisor());
        (await revisor.ValidarAsync(aplicado)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await revisor.RechazarAsync(rechazado, "Corrija")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var scope = factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(new PosponerAutoAplicacionCommand(aplicado));
        await mediator.Send(new PosponerAutoAplicacionCommand(rechazado));

        var trasAplicado = await ConsultasAplicar.RevisionAsync(Cs, aplicado);
        trasAplicado.Estado.ShouldBe((byte)1);
        trasAplicado.FechaProximoIntento.ShouldBeNull();
        var trasRechazado = await ConsultasAplicar.RevisionAsync(Cs, rechazado);
        trasRechazado.Estado.ShouldBe((byte)0);
        trasRechazado.FechaProximoIntento.ShouldBeNull();
        trasRechazado.MotivoRechazo.ShouldBe("Corrija");
    }
}
