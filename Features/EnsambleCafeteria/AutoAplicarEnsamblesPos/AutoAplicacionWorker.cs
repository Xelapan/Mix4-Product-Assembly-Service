using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;

/// <summary>
/// Servicio en segundo plano de la auto-aplicación. Cada <c>IntervaloMinutos</c> busca los ensambles En revisión cuyo plazo venció y
/// los aplica uno por uno, cada uno en su propio ámbito y transacción: lo que falla en uno (faltantes, responsable de baja) no
/// bloquea a los demás. Un intento fallido se pospone a la hora límite del día siguiente, sin límite de intentos. No hay sesión de
/// Mix4 Core: los movimientos quedan a nombre del usuario de sistema.
/// </summary>
public sealed class AutoAplicacionWorker(
    IServiceScopeFactory ambitos,
    IOptions<OpcionesAutoAplicacion> opciones,
    ILogger<AutoAplicacionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configuracion = opciones.Value;
        if (!configuracion.Habilitada)
        {
            logger.LogInformation("La auto-aplicación de ensambles está deshabilitada.");
            return;
        }

        using var temporizador = new PeriodicTimer(TimeSpan.FromMinutes(configuracion.IntervaloMinutos));
        try
        {
            do
            {
                try
                {
                    await EjecutarCicloAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Un ciclo fallido (p. ej. la base no responde) no debe detener el servicio: se reintenta en el siguiente.
                    logger.LogError(ex, "Falló un ciclo de la auto-aplicación de ensambles.");
                }
            }
            while (await temporizador.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Apagado ordenado.
        }
    }

    /// <summary>Un ciclo: aplica los vencidos y devuelve cuántos quedaron aplicados. Público para probarlo con el reloj ajustado.</summary>
    public async Task<int> EjecutarCicloAsync(CancellationToken ct)
    {
        List<int> vencidos;
        using (var ambito = ambitos.CreateScope())
        {
            var db = ambito.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
            var ahora = ambito.ServiceProvider.GetRequiredService<IRelojGuatemala>().Ahora();
            vencidos = await db.EnsamblesPos
                .AsNoTracking()
                .Where(d => d.Estado == EstadoEnsamblePos.EnRevision && d.FechaProximoIntento <= ahora)
                .OrderBy(d => d.FechaProximoIntento)
                .ThenBy(d => d.IdEnsamblePos)
                .Select(d => d.IdEnsamblePos)
                .ToListAsync(ct);
        }

        var aplicados = 0;
        foreach (var id in vencidos)
        {
            ct.ThrowIfCancellationRequested();
            if (await IntentarAsync(id, ct))
                aplicados++;
        }

        return aplicados;
    }

    private async Task<bool> IntentarAsync(int idEnsamblePos, CancellationToken ct)
    {
        string motivo;
        try
        {
            using var ambito = ambitos.CreateScope();
            await ambito.ServiceProvider.GetRequiredService<IMediator>().Send(new AutoAplicarEnsamblePosCommand(idEnsamblePos), ct);

            return await FueAplicadoAsync(idEnsamblePos, ct);
        }
        catch (Exception ex) when (ex is ReglaNegocioException or FaltanteExistenciasException)
        {
            // Faltantes, responsable dado de baja, destino inválido o conflicto con quien llegó primero. Los mensajes no llevan el
            // código de empleado.
            motivo = ex.Message;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Imprevisto (base caída, configuración): no se pospone, se reintenta en el siguiente ciclo.
            logger.LogError(ex, "No se pudo auto-aplicar el ensamble {IdEnsamblePos}.", idEnsamblePos);
            return false;
        }

        using (var ambito = ambitos.CreateScope())
            await ambito.ServiceProvider.GetRequiredService<IMediator>().Send(new PosponerAutoAplicacionCommand(idEnsamblePos), ct);

        logger.LogWarning("Auto-aplicación del ensamble {IdEnsamblePos} pospuesta: {Motivo}", idEnsamblePos, motivo);
        return false;
    }

    private async Task<bool> FueAplicadoAsync(int idEnsamblePos, CancellationToken ct)
    {
        using var ambito = ambitos.CreateScope();
        var db = ambito.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
        return await db.EnsamblesPos.AsNoTracking()
            .AnyAsync(d => d.IdEnsamblePos == idEnsamblePos && d.Estado == EstadoEnsamblePos.Aplicado && d.AplicadoAutomatico, ct);
    }
}
