using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;

public class ObtenerOpcionesPlatilloHandler(
    EnsambleCafDbContext db,
    IMapper mapper) : IRequestHandler<ObtenerOpcionesPlatilloQuery, IReadOnlyList<OpcionTipoDto>>
{
    public async Task<IReadOnlyList<OpcionTipoDto>> Handle(ObtenerOpcionesPlatilloQuery request, CancellationToken cancellationToken)
    {
        var articulo = await db.Articulos
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.IdArticulo == request.IdPlatillo && a.Debaja == null, cancellationToken);

        if (articulo == null || string.IsNullOrWhiteSpace(articulo.AliasPos) || articulo.IdCategoriaArticulo != 19)
        {
            throw new NoEncontradoException($"El platillo {request.IdPlatillo} no fue encontrado o no es un plato fuerte.");
        }

        var tieneFormula = await db.Formulaciones
            .AsNoTracking()
            .AnyAsync(f => f.IdArticulo == request.IdPlatillo && f.IdEstado == 4 && f.Debaja == null, cancellationToken);

        if (!tieneFormula)
        {
            throw new NoEncontradoException($"El platillo {request.IdPlatillo} no tiene fórmula autorizada.");
        }

        var aliasPos = articulo.AliasPos.Trim();

        var tipos = await db.Set<TipoOpcionFila>()
            .FromSql($"exec Pos_BusquedaOpcion @TipoBusqueda = 1, @idarticulo = {aliasPos}")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (tipos.Count == 0)
        {
            throw new NoEncontradoException($"El platillo {request.IdPlatillo} no tiene opciones configuradas.");
        }

        var opcionesPorTipo = new List<(TipoOpcionFila Tipo, List<OpcionFila> Filas)>();
        foreach (var tipo in tipos)
        {
            var filas = await db.Set<OpcionFila>()
                .FromSql($"exec Pos_BusquedaOpcion @TipoBusqueda = 2, @idarticulo = {aliasPos}, @idopciontipo = {tipo.IdOpcionTipo}")
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            opcionesPorTipo.Add((tipo, filas));
        }

        // Una opción sin fórmula autorizada no se puede ensamblar; el tipo se conserva aunque quede vacío.
        var idsArticulo = opcionesPorTipo.SelectMany(t => t.Filas).Select(f => f.IdArticulo).Distinct().ToList();
        var conFormula = (await db.Formulaciones
                .AsNoTracking()
                .Where(f => idsArticulo.Contains(f.IdArticulo) && f.IdEstado == 4 && f.Debaja == null)
                .Select(f => f.IdArticulo)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var resultado = new List<OpcionTipoDto>();
        foreach (var (tipo, filas) in opcionesPorTipo)
        {
            var opcionesDto = mapper.Map<List<OpcionPlatilloDto>>(filas.Where(f => conFormula.Contains(f.IdArticulo)).ToList());
            resultado.Add(new OpcionTipoDto(tipo.IdOpcionTipo, tipo.OpcionTipo, opcionesDto));
        }

        return resultado;
    }
}
