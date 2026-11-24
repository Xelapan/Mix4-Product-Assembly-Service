using AutoMapper;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

/// <summary>
/// Fila del egreso → línea del DTO, para <c>ProjectTo</c> (solo lectura). <c>Monto</c> se ignora: lo calcula el
/// handler en memoria con <c>Monto.De</c> porque el redondeo A5 no se traduce a SQL.
/// </summary>
public class MateriasPrimasDescargadasProfile : Profile
{
    public MateriasPrimasDescargadasProfile()
    {
        CreateMap<LineaMateriaPrimaFila, LineaMateriaPrimaDto>()
            .ForMember(d => d.Monto, o => o.Ignore());
    }
}
