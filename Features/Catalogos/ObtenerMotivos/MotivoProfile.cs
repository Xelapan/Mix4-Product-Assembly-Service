using AutoMapper;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerMotivos;

public class MotivoProfile : Profile
{
    public MotivoProfile()
    {
        CreateMap<TipoMovimiento, MotivoDto>()
            .ForCtorParam(nameof(MotivoDto.IdMotivo), o => o.MapFrom(s => s.IdTipoMov))
            .ForCtorParam(nameof(MotivoDto.Nombre), o => o.MapFrom(s => s.Nombre));
    }
}

public sealed record MotivoDto(int IdMotivo, string Nombre);
