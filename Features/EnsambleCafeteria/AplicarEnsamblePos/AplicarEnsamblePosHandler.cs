using MediatR;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AplicarEnsamblePos;

public class AplicarEnsamblePosHandler(
    IAutorizacionCafeteria autorizacion,
    AplicadorEnsamble aplicador,
    IResponsables responsables,
    IUsuarioActual usuarioActual) : IRequestHandler<AplicarEnsamblePosCommand, AplicarEnsamblePosDto>
{
    public async Task<AplicarEnsamblePosDto> Handle(AplicarEnsamblePosCommand request, CancellationToken ct)
    {
        if (!Guid.TryParse(usuarioActual.IdUsuarioMix3, out var idUsuario))
            throw new AccesoDenegadoException("La sesión no trae un identificador de usuario válido.");

        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, ct);
        ensamblePos.VerificarAplicable();

        Responsable responsable;
        if (!string.IsNullOrWhiteSpace(request.CodigoEmpleado))
        {
            responsable = await responsables.BuscarPorCodigoAsync(request.CodigoEmpleado.Trim(), ct)
                ?? throw new ReglaNegocioException("El código de empleado indicado no corresponde a un empleado de alta.");
        }
        else if (ensamblePos.Estado == EstadoEnsamblePos.Completado && ensamblePos.IdResponsable is { } idGuardado)
        {
            responsable = await responsables.BuscarPorIdAsync(idGuardado, ct)
                ?? throw new ReglaNegocioException("El responsable asignado ya no es un empleado de alta.");
        }
        else
        {
            throw new ReglaNegocioException("Debe indicar el código de empleado del responsable para aplicar.");
        }

        var resultado = await aplicador.AplicarAsync(ensamblePos, idUsuario, usuarioActual.IdUsuarioMix4, responsable, ct);

        return AplicarEnsamblePosDto.Desde(ensamblePos, resultado.Plan, resultado.Movimientos, resultado.Responsable);
    }
}
