using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>El servicio en segundo plano: apagado no hace nada, un ciclo procesa cada vencido por separado y el hilo corre solo.</summary>
[Collection("Aplicar")]
public class AutoAplicacionWorkerTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime Martes18h = new(2026, 11, 24, 18, 0, 0);
    private static readonly DateTime Miercoles18h = new(2026, 11, 25, 18, 0, 0);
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
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, Martes18h.AddDays(-1), Martes18h);
        return id;
    }

    [Fact]
    public async Task Deshabilitada_no_hace_nada_aunque_haya_ensambles_vencidos()
    {
        await NeutralizarPendientesAsync();
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await VencidoAsync();
        using var factory = new ApiFactoryReloj(fixture, new RelojAjustable(Martes18h));   // Habilitada=false por omisión en las pruebas
        var worker = factory.Services.GetRequiredService<AutoAplicacionWorker>();

        await worker.StartAsync(CancellationToken.None);
        await (worker.ExecuteTask ?? Task.CompletedTask).WaitAsync(TimeSpan.FromSeconds(10));
        await worker.StopAsync(CancellationToken.None);

        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Un_ciclo_procesa_cada_vencido_por_separado_y_un_fallo_no_bloquea_a_los_demas()
    {
        await NeutralizarPendientesAsync();
        await Siembra1052.ExistenciasEsperanzaAsync(Cs, panQ050: 100.00000m);
        var conBaja = await VencidoAsync();
        await ConsultasAplicar.AsignarResponsableAsync(Cs, conBaja, 98002);
        var primero = await VencidoAsync();
        var segundo = await VencidoAsync();
        using var factory = new ApiFactoryReloj(fixture, new RelojAjustable(Martes18h));

        var aplicados = await factory.Services.GetRequiredService<AutoAplicacionWorker>().EjecutarCicloAsync(CancellationToken.None);

        aplicados.ShouldBe(2);
        (await ConsultasAplicar.RevisionAsync(Cs, primero)).Estado.ShouldBe((byte)1);
        (await ConsultasAplicar.RevisionAsync(Cs, segundo)).Estado.ShouldBe((byte)1);
        var pospuesto = await ConsultasAplicar.RevisionAsync(Cs, conBaja);
        pospuesto.Estado.ShouldBe((byte)2);
        pospuesto.FechaProximoIntento.ShouldBe(Miercoles18h);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, conBaja)).ShouldBeEmpty();
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, primero)).Count.ShouldBe(5);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, segundo)).Count.ShouldBe(5);
    }

    [Fact]
    public async Task Habilitada_el_hilo_de_fondo_aplica_los_vencidos_solo_al_arrancar()
    {
        await NeutralizarPendientesAsync();
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await VencidoAsync();
        using var factory = new ApiFactoryReloj(fixture, new RelojAjustable(Martes18h),
            new Dictionary<string, string?> { ["EnsamblePos:AutoAplicacion:Habilitada"] = "true" });

        using var cliente = factory.CreateClient();   // arranca el servidor y, con él, el servicio en segundo plano

        byte estado = 2;
        for (var i = 0; i < 60 && estado != 1; i++)
        {
            await Task.Delay(500);
            estado = (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado;
        }
        estado.ShouldBe((byte)1);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).AplicadoAutomatico.ShouldBeTrue();
    }
}
