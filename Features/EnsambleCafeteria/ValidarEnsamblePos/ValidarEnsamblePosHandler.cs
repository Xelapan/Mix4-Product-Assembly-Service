using MediatR;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.ValidarEnsamblePos;

/// <summary>
/// Valida el ensamble en revisión de un destino asignado al usuario. La transacción la abre el <c>TransactionBehavior</c>;
/// el usuario de los movimientos es quien valida.
/// </summary>
public class ValidarEnsamblePosHandler(
    IAutorizacionCafeteria autorizacion,
    AplicadorEnsamble aplicador,
    IUsuarioActual usuarioActual) : IRequestHandler<ValidarEnsamblePosCommand, ValidarEnsamblePosDto>
{
    public async Task<ValidarEnsamblePosDto> Handle(ValidarEnsamblePosCommand request, CancellationToken ct)
    {
        if (!Guid.TryParse(usuarioActual.IdUsuarioMix3, out var idUsuario))
            throw new AccesoDenegadoException("La sesión no trae un identificador de usuario válido.");

        var ensamblePos = await autorizacion.CargarEnsamblePosParaRevisionAsync(request.IdEnsamblePos, ct);

        var resultado = await aplicador.AplicarAsync(ensamblePos, idUsuario, usuarioActual.IdUsuarioMix4, automatico: false, ct);

        return ValidarEnsamblePosDto.Desde(ensamblePos, resultado.Plan, resultado.Movimientos, resultado.Responsable);
    }
}
