using AutoMapper;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;

public class OpcionesPlatilloProfile : Profile
{
    public OpcionesPlatilloProfile()
    {
        CreateMap<OpcionFila, OpcionPlatilloDto>();
        CreateMap<TipoOpcionFila, OpcionTipoDto>()
            .ForCtorParam(nameof(OpcionTipoDto.IdOpcionTipo), o => o.MapFrom(s => s.IdOpcionTipo))
            .ForCtorParam(nameof(OpcionTipoDto.Nombre), o => o.MapFrom(s => s.OpcionTipo))
            .ForCtorParam(nameof(OpcionTipoDto.Opciones), o => o.MapFrom(_ => new List<OpcionPlatilloDto>()));
    }
}

public sealed record OpcionTipoDto(string IdOpcionTipo, string Nombre, IReadOnlyList<OpcionPlatilloDto> Opciones);
public sealed record OpcionPlatilloDto(int IdArticulo, string? Nombre);
