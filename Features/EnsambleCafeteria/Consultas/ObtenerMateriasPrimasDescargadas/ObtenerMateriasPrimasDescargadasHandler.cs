using AutoMapper;
using AutoMapper.QueryableExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

public class ObtenerMateriasPrimasDescargadasHandler(
    EnsambleCafDbContext db,
    IAutorizacionCafeteria autorizacion,
    IMapper mapper) : IRequestHandler<ObtenerMateriasPrimasDescargadasQuery, MateriasPrimasDescargadasDto>
{
    public async Task<MateriasPrimasDescargadasDto> Handle(ObtenerMateriasPrimasDescargadasQuery request, CancellationToken ct)
    {
        var idEnsamblePos = request.IdEnsamblePos;

        if (request.ParaHistorialRevision)
            await autorizacion.ValidarEnsamblePosParaHistorialRevisionAsync(idEnsamblePos, ct);
        else
            await autorizacion.ValidarEnsamblePosParaLecturaAsync(idEnsamblePos, ct);

        var ensamblePos = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.IdEgreso })
            .FirstOrDefaultAsync(ct)
            ?? throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");

        if (ensamblePos.IdEgreso is not { } idEgreso)
            return new MateriasPrimasDescargadasDto { IdEnsamblePos = idEnsamblePos, Descargado = false, Total = Monto.Cero.Valor };

        var filas = await (
                from m in db.DetallesMovimiento.AsNoTracking()
                where m.IdMovInventario == idEgreso
                join a in db.Articulos.AsNoTracking() on m.IdArticulo equals a.IdArticulo into articulos
                from a in articulos.DefaultIfEmpty()
                orderby a.Nombre, m.IdArticulo
                select new LineaMateriaPrimaFila
                {
                    IdArticulo = m.IdArticulo,
                    Articulo = a.Nombre ?? string.Empty,
                    Cantidad = m.Cantidad,
                    Costo = m.Costo
                })
            .ProjectTo<LineaMateriaPrimaDto>(mapper.ConfigurationProvider)
            .ToListAsync(ct);

        var idsArticulo = filas.Select(f => f.IdArticulo).Distinct().ToList();
        var unidades = await UnidadesArticulo.NombresAsync(db, idsArticulo, ct);

        var lineas = filas.Select(l =>
        {
            var cantidad = new Cantidad(l.Cantidad);
            var costo = new Monto(l.Costo);
            return l with
            {
                Unidad = unidades.GetValueOrDefault(l.IdArticulo) ?? string.Empty,
                Cantidad = cantidad.Valor,
                Costo = costo.Valor,
                Monto = Monto.De(cantidad, costo).Valor
            };
        }).ToList();

        var total = lineas.Aggregate(Monto.Cero, (suma, l) => suma + new Monto(l.Monto));

        return new MateriasPrimasDescargadasDto
        {
            IdEnsamblePos = idEnsamblePos,
            IdEgreso = idEgreso,
            Descargado = true,
            Lineas = lineas,
            Total = total.Valor
        };
    }
}
