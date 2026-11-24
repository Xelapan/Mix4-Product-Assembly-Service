using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;

/// <summary>
/// Aplica el ensamble vencido con el mismo <see cref="AplicadorEnsamble"/> que usa la validación del destino. No hay sesión: el
/// usuario de los movimientos es el de sistema de <c>EnsamblePos:UsuarioSistema</c>. Cualquier regla de negocio que no se cumpla
/// (faltantes, responsable dado de baja, destino inválido) lanza su excepción y el <c>TransactionBehavior</c> revierte lo escrito;
/// quien llama decide posponer.
/// </summary>
public class AutoAplicarEnsamblePosHandler(
    EnsambleCafDbContext db,
    AplicadorEnsamble aplicador,
    IRelojGuatemala reloj,
    IConfiguration configuration) : IRequestHandler<AutoAplicarEnsamblePosCommand, Unit>
{
    public async Task<Unit> Handle(AutoAplicarEnsamblePosCommand request, CancellationToken ct)
    {
        var ensamblePos = await db.EnsamblesPos
            .Include(d => d.Renglones)
            .ThenInclude(r => r.Opciones)
            .FirstOrDefaultAsync(d => d.IdEnsamblePos == request.IdEnsamblePos, ct);

        // Otro lo validó, lo rechazó o lo eliminó mientras tanto, o todavía no vence: no hay nada que hacer.
        if (ensamblePos is null || ensamblePos.Estado != EstadoEnsamblePos.EnRevision
            || ensamblePos.FechaProximoIntento is not { } vence || vence > reloj.Ahora())
            return Unit.Value;

        if (!Guid.TryParse(configuration["EnsamblePos:UsuarioSistema"], out var idUsuarioSistema))
            throw new InvalidOperationException("EnsamblePos:UsuarioSistema debe ser el GUID del usuario de sistema.");

        await aplicador.AplicarAsync(ensamblePos, idUsuarioSistema, idUsuarioMix4: null, automatico: true, ct);
        return Unit.Value;
    }
}

public class PosponerAutoAplicacionHandler(
    EnsambleCafDbContext db,
    IRelojGuatemala reloj,
    Microsoft.Extensions.Options.IOptions<Common.Configuration.OpcionesAutoAplicacion> opciones) : IRequestHandler<PosponerAutoAplicacionCommand, Unit>
{
    public async Task<Unit> Handle(PosponerAutoAplicacionCommand request, CancellationToken ct)
    {
        var ensamblePos = await db.EnsamblesPos.FirstOrDefaultAsync(
            d => d.IdEnsamblePos == request.IdEnsamblePos && d.Estado == EstadoEnsamblePos.EnRevision, ct);
        if (ensamblePos is null)
            return Unit.Value;   // ya lo resolvió otro: no se pisa

        ensamblePos.PosponerAutoAplicacion(reloj.Ahora(), opciones.Value.HoraLimiteTiempo);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Entre leerlo y guardar, otro cambió su estado (Estado es token de concurrencia): tampoco se pisa.
        }

        return Unit.Value;
    }
}
