using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.RechazarEnsamblePos;

/// <summary>
/// Devuelve el ensamble a borrador con el motivo. Exige el rol de revisión y el destino asignado; quien creó el ensamble no puede
/// rechazarlo. Si otra solicitud (validar, rechazar o la auto-aplicación) lo resolvió antes, cuenta la que llegó primero.
/// </summary>
public class RechazarEnsamblePosHandler(
    IAutorizacionCafeteria autorizacion,
    IUsuarioActual usuarioActual,
    IRelojGuatemala reloj,
    EnsambleCafDbContext db) : IRequestHandler<RechazarEnsamblePosCommand, Unit>
{
    public async Task<Unit> Handle(RechazarEnsamblePosCommand request, CancellationToken ct)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosParaRevisionAsync(request.IdEnsamblePos, ct);

        ensamblePos.Rechazar(request.Motivo, usuarioActual.IdUsuarioMix3, usuarioActual.IdUsuarioMix4, reloj.Ahora());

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
