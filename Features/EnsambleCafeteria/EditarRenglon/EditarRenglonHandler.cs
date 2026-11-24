using MediatR;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EditarRenglon;

public class EditarRenglonHandler(
    IAutorizacionCafeteria autorizacion,
    IConfiguracionOpciones configuracionOpciones,
    EnsambleCafDbContext db) : IRequestHandler<EditarRenglonCommand, int>
{
    public async Task<int> Handle(EditarRenglonCommand request, CancellationToken cancellationToken)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, cancellationToken);

        var config = await configuracionOpciones.ObtenerAsync(request.IdPlatillo, cancellationToken);

        var opciones = request.Opciones
            .Select(o => new OpcionElegida(o.IdOpcionTipo, o.IdArticulo))
            .ToList();

        var idRenglonResultante = ensamblePos.EditarRenglon(
            request.IdRenglon,
            new Cantidad(request.Cantidad),
            opciones,
            config);

        await db.SaveChangesAsync(cancellationToken);

        return idRenglonResultante;
    }
}
