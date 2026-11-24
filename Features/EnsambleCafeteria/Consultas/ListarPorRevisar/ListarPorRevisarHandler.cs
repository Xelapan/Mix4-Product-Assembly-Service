using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarPorRevisar;

/// <summary>
/// Lectura de solo lectura (<c>AsNoTracking</c>, sin instanciar el agregado): los En revisión de los destinos del usuario del más
/// antiguo al más reciente por fecha de envío, y una consulta por tabla de nombres. Sin el rol de revisión, 403.
/// </summary>
public class ListarPorRevisarHandler(
    EnsambleCafDbContext db,
    IAutorizacionCafeteria autorizacion,
    ServicioCalculoEnsamble calculo) : IRequestHandler<ListarPorRevisarQuery, IReadOnlyList<PorRevisarDto>>
{
    public async Task<IReadOnlyList<PorRevisarDto>> Handle(ListarPorRevisarQuery request, CancellationToken ct)
    {
        autorizacion.ValidarRolRevision();

        var destinos = (await autorizacion.ObtenerDestinosAsignadosAsync(ct)).Select(id => new BodegaDestino(id)).ToList();
        if (destinos.Count == 0)
            return [];

        var filas = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.Estado == EstadoEnsamblePos.EnRevision && destinos.Contains(d.Destino!))
            .OrderBy(d => d.FechaEnvio)
            .ThenBy(d => d.IdEnsamblePos)
            .Select(d => new
            {
                d.IdEnsamblePos, d.Fecha, d.FechaEnvio, d.FechaProximoIntento, d.IdBodega, d.IdUsuario, d.IdUsuarioEnvio,
                d.Motivo, d.Destino, d.IdResponsable,
                RenglonesDetalle = d.Renglones.Select(r => new
                {
                    r.IdPlatillo,
                    r.Cantidad,
                    Opciones = r.Opciones.Select(o => new { o.IdOpcionTipo, o.IdArticulo }).ToList()
                }).ToList()
            })
            .ToListAsync(ct);

        var entradasCosto = filas
            .Select(f => (
                f.IdEnsamblePos,
                f.IdBodega,
                Items: (IReadOnlyList<ItemSolicitado>)f.RenglonesDetalle
                    .SelectMany(r => Renglon.ItemsDe(
                        r.IdPlatillo, r.Cantidad, r.Opciones.Select(o => new OpcionElegida(o.IdOpcionTipo, o.IdArticulo))))
                    .ToList()))
            .ToList();
        var costos = await calculo.CalcularCostosAsync(entradasCosto, ct);

        var entidades = await NombresConsulta.EntidadesAsync(db,
            filas.Select(f => f.IdBodega).Concat(filas.Select(f => f.Destino!.IdEntidad)).Distinct().ToList(), ct);
        var motivos = await NombresConsulta.MotivosAsync(db,
            filas.Where(f => f.Motivo is not null).Select(f => (int)f.Motivo!.Valor).Distinct().ToList(), ct);
        var usuarios = await NombresConsulta.UsuariosAsync(db,
            filas.SelectMany(f => new[] { f.IdUsuario, f.IdUsuarioEnvio }).OfType<string>(), ct);
        var responsables = await NombresConsulta.ResponsablesAsync(db,
            filas.Where(f => f.IdResponsable is not null).Select(f => f.IdResponsable!.Value).Distinct().ToList(), ct);

        return filas.Select(f => new PorRevisarDto
        {
            IdEnsamblePos = f.IdEnsamblePos,
            Fecha = f.Fecha,
            FechaEnvio = f.FechaEnvio,
            FechaLimite = f.FechaProximoIntento,
            IdBodega = f.IdBodega,
            Bodega = entidades.GetValueOrDefault(f.IdBodega) ?? string.Empty,
            IdUsuarioMix3 = f.IdUsuario,
            Usuario = NombresConsulta.NombreUsuario(usuarios, f.IdUsuario),
            UsuarioEnvio = f.IdUsuarioEnvio is null ? null : NombresConsulta.NombreUsuario(usuarios, f.IdUsuarioEnvio),
            IdMotivo = f.Motivo is null ? null : (int)f.Motivo.Valor,
            Motivo = f.Motivo is null ? null : motivos.GetValueOrDefault((int)f.Motivo.Valor) ?? f.Motivo.Nombre,
            IdDestino = f.Destino!.IdEntidad,
            Destino = entidades.GetValueOrDefault(f.Destino.IdEntidad),
            Renglones = f.RenglonesDetalle.Count,
            Costo = costos.GetValueOrDefault(f.IdEnsamblePos),
            IdResponsable = f.IdResponsable,
            Responsable = f.IdResponsable is { } r ? responsables.GetValueOrDefault(r) : null
        }).ToList();
    }
}
