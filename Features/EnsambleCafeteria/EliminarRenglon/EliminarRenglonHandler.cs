using MediatR;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarRenglon;

public class EliminarRenglonHandler(
    IAutorizacionCafeteria autorizacion,
    EnsambleCafDbContext db) : IRequestHandler<EliminarRenglonCommand, Unit>
{
    public async Task<Unit> Handle(EliminarRenglonCommand request, CancellationToken cancellationToken)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, cancellationToken);

        ensamblePos.EliminarRenglon(request.IdRenglon);

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
