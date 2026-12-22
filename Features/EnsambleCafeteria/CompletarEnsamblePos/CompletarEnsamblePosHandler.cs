using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CompletarEnsamblePos;

public class CompletarEnsamblePosHandler(
    IAutorizacionCafeteria autorizacion,
    ServicioCalculoEnsamble calculo,
    IMovimientosInventario movimientos,
    IResponsables responsables,
    IUsuarioActual usuarioActual,
    IRelojGuatemala reloj,
    ConfiguracionEntidades entidades,
    EnsambleCafDbContext db) : IRequestHandler<CompletarEnsamblePosCommand, Unit>
{
    public async Task<Unit> Handle(CompletarEnsamblePosCommand request, CancellationToken ct)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, ct);
        ensamblePos.VerificarCompletable();

        await movimientos.ValidarDestinoAsync(ensamblePos.Destino!.IdEntidad, ensamblePos.IdBodega, ct);

        if (!entidades.MotivoPermitidoParaDestino(ensamblePos.Motivo!.Id, ensamblePos.Destino!.IdEntidad))
            throw new ReglaNegocioException(
                $"El motivo {ensamblePos.Motivo.Id} no está permitido para el destino {ensamblePos.Destino.IdEntidad}.");

        var codigo = request.CodigoEmpleado!.Trim();
        var responsable = await responsables.BuscarPorCodigoAsync(codigo, ct)
            ?? throw new ReglaNegocioException("El código de empleado indicado no corresponde a un empleado de alta.");

        var resultado = await calculo.CalcularAsync(ensamblePos.IdBodega, ensamblePos.ItemsAEnsamblar(), ct: ct);

        ensamblePos.Completar(resultado, responsable.IdEntidad, usuarioActual.IdUsuarioMix3, usuarioActual.IdUsuarioMix4, reloj.Ahora());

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
