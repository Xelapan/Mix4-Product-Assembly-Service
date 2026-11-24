using AutoMapper;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerPlatosFuertes;

public class PlatoFuerteProfile : Profile
{
    public PlatoFuerteProfile()
    {
        CreateMap<Articulo, PlatoFuerteDto>()
            .ForMember(d => d.Precio, o => o.MapFrom(s => s.Precio));
    }
}

public sealed record PlatoFuerteDto(int IdArticulo, string Nombre, decimal Precio);
