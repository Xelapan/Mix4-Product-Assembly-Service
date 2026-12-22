using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CambiarEncabezado;

public class CambiarEncabezadoHandler(
    IAutorizacionCafeteria autorizacion,
    EnsambleCafDbContext db,
    ConfiguracionEntidades entidades) : IRequestHandler<CambiarEncabezadoCommand, Unit>
{
    public async Task<Unit> Handle(CambiarEncabezadoCommand request, CancellationToken cancellationToken)
    {
        var ensamblePos = await autorizacion.CargarEnsamblePosAsync(request.IdEnsamblePos, cancellationToken);

        BodegaDestino? destino = null;
        if (request.IdDestino.HasValue)
        {
            var idDestino = request.IdDestino.Value;
            var esValido = await db.Entidades
                .AsNoTracking()
                .Where(entidades.DestinoPermitido())
                .AnyAsync(e => e.IdEntidad == idDestino, cancellationToken);

            if (!esValido)
            {
                throw new ReglaNegocioException($"La bodega destino {request.IdDestino.Value} no es válida o no está permitida.");
            }

            destino = new BodegaDestino(request.IdDestino.Value);
        }

        Motivo? motivo = null;
        if (request.IdMotivo.HasValue)
        {
            var idMotivo = request.IdMotivo.Value;
            var permitido = entidades.MotivoPermitidoParaDestino(idMotivo, request.IdDestino);
            var nombre = permitido
                ? await db.TiposMovimiento
                    .AsNoTracking()
                    .Where(t => t.IdTipoMov == idMotivo && t.Debaja == null)
                    .Select(t => t.Nombre)
                    .FirstOrDefaultAsync(cancellationToken)
                : null;

            motivo = nombre is null
                ? throw new ReglaNegocioException(request.IdDestino.HasValue
                    ? $"El motivo {idMotivo} no está permitido para el destino {request.IdDestino.Value}."
                    : $"El motivo {idMotivo} no es válido o no está permitido.")
                : Motivo.De(idMotivo, nombre);
        }

        ensamblePos.CambiarEncabezado(motivo, request.Observaciones, destino);

        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
