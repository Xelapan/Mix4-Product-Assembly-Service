using MediatR;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CrearEnsamblePos;

public class CrearEnsamblePosHandler(
    IAutorizacionCafeteria autorizacion,
    IUsuarioActual usuarioActual,
    IRelojGuatemala reloj,
    IResponsables responsables,
    EnsambleCafDbContext db) : IRequestHandler<CrearEnsamblePosCommand, int>
{
    public async Task<int> Handle(CrearEnsamblePosCommand request, CancellationToken cancellationToken)
    {
        await autorizacion.ValidarBodegaAsync(request.IdBodega, cancellationToken);

        int? idResponsable = null;
        var codigo = request.CodigoEmpleado?.Trim();
        if (!string.IsNullOrEmpty(codigo))
        {
            var responsable = await responsables.BuscarPorCodigoAsync(codigo, cancellationToken)
                ?? throw new ReglaNegocioException("El código de empleado indicado no corresponde a un empleado de alta.");
            idResponsable = responsable.IdEntidad;
        }

        var ensamblePos = EnsamblePos.Crear(
            request.IdBodega,
            usuarioActual.IdUsuarioMix3,
            reloj.Ahora(),
            usuarioActual.IdUsuarioMix4);

        ensamblePos.AsignarResponsable(idResponsable);

        db.EnsamblesPos.Add(ensamblePos);
        await db.SaveChangesAsync(cancellationToken);

        return ensamblePos.IdEnsamblePos;
    }
}
