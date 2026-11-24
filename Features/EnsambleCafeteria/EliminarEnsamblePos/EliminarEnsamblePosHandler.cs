using MediatR;
using Microsoft.Extensions.Configuration;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarEnsamblePos;

public class EliminarEnsamblePosHandler(
    IAutorizacionCafeteria autorizacion,
    IUsuarioActual usuarioActual,
    IRelojGuatemala reloj,
    IConfiguration configuration,
    EnsambleCafDbContext db) : IRequestHandler<EliminarEnsamblePosCommand, Unit>
{
    public async Task<Unit> Handle(EliminarEnsamblePosCommand request, CancellationToken cancellationToken)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, cancellationToken);

        var soloCreador = configuration.GetValue("Eliminacion:SoloCreador", false);
        if (soloCreador && !string.Equals(usuarioActual.IdUsuarioMix3, ensamblePos.IdUsuario, StringComparison.OrdinalIgnoreCase))
        {
            throw new AccesoDenegadoException("Solo quien creó el ensamble puede eliminarlo.");
        }

        ensamblePos.Eliminar(reloj.Ahora(), usuarioActual.IdUsuarioMix4);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            await autorizacion.ManejarConflictoConcurrenciaAsync(request.IdEnsamblePos, cancellationToken);
        }

        return Unit.Value;
    }
}
