using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Model;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

/// <summary>Lo que se escribió al aplicar: el plan de movimientos, sus números y el responsable.</summary>
public sealed record ResultadoAplicacion(MovimientosPlaneados Plan, MovimientosAplicados Movimientos, Responsable Responsable);

/// <summary>
/// Aplica un ensamble que está en revisión: valida el responsable guardado, calcula con las existencias bloqueadas
/// (<c>UPDLOCK, HOLDLOCK</c>), escribe los cinco movimientos y marca el ensamble como aplicado. Lo usan la validación del
/// destino y la auto-aplicación; la única diferencia es el usuario de los movimientos, que llega como parámetro porque la
/// auto-aplicación no tiene sesión. No abre transacción: la abre el <c>TransactionBehavior</c> del comando que lo invoca.
/// </summary>
public class AplicadorEnsamble(
    IAutorizacionCafeteria autorizacion,
    [FromKeyedServices("aplicar")] ServicioCalculoEnsamble calculo,
    IMovimientosInventario movimientos,
    IResponsables responsables,
    IRelojGuatemala reloj,
    IOptions<TipoOperacion> tipos,
    EnsambleCafDbContext db)
{
    public async Task<ResultadoAplicacion> AplicarAsync(
        EnsamblePos ensamblePos, Guid idUsuario, int? idUsuarioMix4, bool automatico, CancellationToken ct)
    {
        ensamblePos.VerificarEnRevisionParaAplicar();
        ensamblePos.VerificarAplicable();

        // Antes de escribir nada: el responsable guardado debe seguir siendo un empleado de alta, porque pudo darse de baja
        // mientras el ensamble estaba en revisión. Los mensajes no repiten el código de empleado.
        var responsable = await ResolverResponsableAsync(ensamblePos.IdResponsable, ct);
        await movimientos.ValidarDestinoAsync(ensamblePos.Destino!.IdEntidad, ensamblePos.IdBodega, ct);

        var idMotivo = ensamblePos.Motivo!.Id;
        var sentidoMotivo = await movimientos.ObtenerSentidoMotivoAsync(idMotivo, ct);
        if (ensamblePos.Motivo.Nombre.Length == 0)
        {
            // La observación de los movimientos lleva el nombre del motivo, que la base del ensamble no guarda.
            var nombre = await db.TiposMovimiento.AsNoTracking()
                .Where(t => t.IdTipoMov == idMotivo)
                .Select(t => t.Nombre)
                .FirstAsync(ct);
            ensamblePos.NombrarMotivo(nombre);
        }

        var resultado = await calculo.CalcularAsync(ensamblePos.IdBodega, ensamblePos.ItemsAEnsamblar(), ct: ct);
        ensamblePos.VerificarCalculo(resultado);

        var fecha = reloj.Ahora();
        var plan = PlanAplicacion.Armar(ensamblePos, resultado, tipos.Value, idUsuario, fecha, sentidoMotivo, responsable.Nombre);

        var idEgreso = await movimientos.RegistrarAsync(plan.Egreso, ct);
        var idIngreso = await movimientos.RegistrarAsync(plan.Ingreso, ct);
        var idEnsamble = await movimientos.RegistrarEnsambleAsync(idIngreso, idEgreso, ct);

        // Orden de bloqueo: materias primas y ítems de la cafetería, luego los ítems del destino; la entrega reutiliza
        // los bloqueos del ingreso.
        var idRecepcion = await movimientos.RegistrarAsync(plan.Recepcion, ct);
        var idEntrega = await movimientos.RegistrarAsync(plan.Entrega, ct);

        // El destino recibe y luego consume lo recibido: va después de la recepción para que el saldo no pase por negativo.
        var idMovimientoMotivo = await movimientos.RegistrarAsync(plan.Motivo, ct);

        var aplicados = new MovimientosAplicados(idEgreso, idIngreso, idEnsamble, idRecepcion, idEntrega, idMovimientoMotivo);
        ensamblePos.Aplicar(resultado, aplicados, fecha, responsable.IdEntidad, idUsuario.ToString(), idUsuarioMix4, automatico);

        // Estado es token de concurrencia: si otra solicitud validó, rechazó o auto-aplicó el ensamble después de cargarlo, el
        // UPDATE no afecta ninguna fila. Sin reintentos: cuenta quien llegó primero y el TransactionBehavior revierte los
        // movimientos ya insertados.
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await autorizacion.ManejarConflictoConcurrenciaAsync(ensamblePos.IdEnsamblePos, ct);
        }

        return new ResultadoAplicacion(plan, aplicados, responsable);
    }

    private async Task<Responsable> ResolverResponsableAsync(int? idGuardado, CancellationToken ct)
    {
        if (idGuardado is not { } id)
            throw new ReglaNegocioException("Debe indicar el responsable para aplicar.");

        return await responsables.BuscarPorIdAsync(id, ct)
            ?? throw new ReglaNegocioException(
                "El responsable guardado ya no es un empleado de alta; rechace el ensamble para que la cafetería indique otro.");
    }
}
