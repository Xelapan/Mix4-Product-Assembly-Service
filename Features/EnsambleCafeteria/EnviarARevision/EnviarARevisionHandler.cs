using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EnviarARevision;

/// <summary>
/// Envía el borrador a revisión. Exige lo mismo que aplicar excepto la existencia: calcula sin bloquear existencias porque
/// los faltantes no impiden enviar y se verifican al validar. Los mensajes no repiten el código de empleado.
/// </summary>
public class EnviarARevisionHandler(
    IAutorizacionCafeteria autorizacion,
    ServicioCalculoEnsamble calculo,
    IMovimientosInventario movimientos,
    IResponsables responsables,
    IUsuarioActual usuarioActual,
    IRelojGuatemala reloj,
    IOptions<OpcionesAutoAplicacion> opciones,
    EnsambleCafDbContext db) : IRequestHandler<EnviarARevisionCommand, Unit>
{
    public async Task<Unit> Handle(EnviarARevisionCommand request, CancellationToken ct)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, ct);
        ensamblePos.VerificarEnviable();

        // El responsable debe seguir siendo un empleado de alta y el destino una bodega válida, como al aplicar.
        _ = await responsables.BuscarPorIdAsync(ensamblePos.IdResponsable!.Value, ct)
            ?? throw new ReglaNegocioException(
                "El responsable guardado ya no es un empleado de alta; indique otro código de empleado.");
        await movimientos.ValidarDestinoAsync(ensamblePos.Destino!.IdEntidad, ensamblePos.IdBodega, ct);

        var resultado = await calculo.CalcularAsync(ensamblePos.IdBodega, ensamblePos.ItemsAEnsamblar(), ct: ct);

        ensamblePos.EnviarARevision(
            resultado, usuarioActual.IdUsuarioMix3, usuarioActual.IdUsuarioMix4, reloj.Ahora(), opciones.Value.HoraLimiteTiempo);

        // Estado es token de concurrencia: si otra solicitud ya cambió el ensamble, cuenta la que llegó primero.
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await autorizacion.ManejarConflictoConcurrenciaAsync(request.IdEnsamblePos, ct);
        }

        return Unit.Value;
    }
}
