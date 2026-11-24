using MediatR;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Puertos;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerResponsable;

/// <summary>
/// Solo lo consulta quien puede aplicar ensambles, es decir, quien tiene al menos una bodega de origen permitida: el
/// catálogo expone nombres de empleados a partir de su código de empleado.
/// </summary>
public class ObtenerResponsableHandler(
    IAutorizacionCafeteria autorizacion,
    IResponsables responsables) : IRequestHandler<ObtenerResponsableQuery, Responsable>
{
    public async Task<Responsable> Handle(ObtenerResponsableQuery request, CancellationToken cancellationToken)
    {
        var permitidas = await autorizacion.ObtenerBodegasPermitidasAsync(cancellationToken);
        if (permitidas.Count == 0)
            throw new AccesoDenegadoException("El usuario no tiene bodegas asignadas para aplicar ensambles.");

        return await responsables.BuscarPorCodigoAsync(request.CodigoEmpleado, cancellationToken)
            ?? throw new NoEncontradoException("No se encontró un empleado de alta con el código indicado.");
    }
}