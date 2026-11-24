using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.GuardarResponsable;

public class GuardarResponsableHandler(
    IAutorizacionCafeteria autorizacion,
    IResponsables responsables,
    EnsambleCafDbContext db) : IRequestHandler<GuardarResponsableCommand, Unit>
{
    public async Task<Unit> Handle(GuardarResponsableCommand request, CancellationToken ct)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, ct);

        int? idResponsable = null;
        var codigo = request.CodigoEmpleado?.Trim();
        if (!string.IsNullOrEmpty(codigo))
        {
            var responsable = await responsables.BuscarPorCodigoAsync(codigo, ct)
                ?? throw new ReglaNegocioException("El código de empleado indicado no corresponde a un empleado de alta.");
            idResponsable = responsable.IdEntidad;
        }

        ensamblePos.AsignarResponsable(idResponsable);

        // Estado y Debaja son tokens de concurrencia: si otra solicitud eliminó o envió el ensamble a revisión mientras tanto,
        // cuenta la que llegó primero.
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
