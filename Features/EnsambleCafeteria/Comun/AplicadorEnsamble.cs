using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using mix4_product_assembly_service.Common.Configuration;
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
/// Aplica un ensamble (desde <c>Borrador</c> o <c>Completado</c>): calcula con las existencias bloqueadas
/// (<c>UPDLOCK, HOLDLOCK</c>), escribe los cinco movimientos y marca el ensamble como aplicado con <c>EstadoRevision.Pendiente</c>.
/// No abre transacción: la abre el <c>TransactionBehavior</c> del comando que lo invoca.
/// </summary>
public class AplicadorEnsamble(
    IAutorizacionCafeteria autorizacion,
    [FromKeyedServices("aplicar")] ServicioCalculoEnsamble calculo,
    IMovimientosInventario movimientos,
    IRelojGuatemala reloj,
    IOptions<TipoOperacion> tipos,
    ConfiguracionEntidades entidades,
    EnsambleCafDbContext db)
{
    public async Task<ResultadoAplicacion> AplicarAsync(
        EnsamblePos ensamblePos, Guid idUsuario, int? idUsuarioMix4, Responsable responsable, CancellationToken ct)
    {
        ensamblePos.VerificarAplicable();

        await movimientos.ValidarDestinoAsync(ensamblePos.Destino!.IdEntidad, ensamblePos.IdBodega, ct);

        if (!entidades.MotivoPermitidoParaDestino(ensamblePos.Motivo!.Id, ensamblePos.Destino!.IdEntidad))
            throw new ReglaNegocioException(
                $"El motivo {ensamblePos.Motivo.Id} no está permitido para el destino {ensamblePos.Destino.IdEntidad}.");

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

        int? idTrasladoEgreso = null;
        int? idTrasladoIngreso = null;
        if (plan.TrasladoEgreso is not null && plan.TrasladoIngreso is not null)
        {
            idTrasladoEgreso = await movimientos.RegistrarAsync(plan.TrasladoEgreso, ct);
            idTrasladoIngreso = await movimientos.RegistrarAsync(plan.TrasladoIngreso, ct);
        }

        var idEgreso = await movimientos.RegistrarAsync(plan.Egreso, ct);
        var idIngreso = await movimientos.RegistrarAsync(plan.Ingreso, ct);
        var idEnsamble = await movimientos.RegistrarEnsambleAsync(idIngreso, idEgreso, ct);

        var idRecepcion = await movimientos.RegistrarAsync(plan.Recepcion, ct);
        var idEntrega = await movimientos.RegistrarAsync(plan.Entrega, ct);

        // El destino recibe y luego consume lo recibido: va después de la recepción para que el saldo no pase por negativo.
        var idMovimientoMotivo = await movimientos.RegistrarAsync(plan.Motivo, ct);

        var aplicados = new MovimientosAplicados(
            idEgreso, idIngreso, idEnsamble, idRecepcion, idEntrega, idMovimientoMotivo,
            idTrasladoEgreso, idTrasladoIngreso);
        ensamblePos.Aplicar(resultado, aplicados, fecha, responsable.IdEntidad, idUsuario.ToString(), idUsuarioMix4);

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
}
