using AutoMapper;
using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarEnsamblesPos;

/// <summary>Fila de lectura (con los nombres ya resueltos) → <see cref="EnsamblePosListadoDto"/>.</summary>
public class ListarEnsamblesPosProfile : Profile
{
    public ListarEnsamblesPosProfile()
    {
        CreateMap<EnsamblePosListadoFila, EnsamblePosListadoDto>()
            .ForMember(d => d.IdUsuarioMix3, o => o.MapFrom(s => s.IdUsuario))
            .ForMember(d => d.IdMotivo, o => o.MapFrom(s => s.Motivo == null ? (int?)null : (int)s.Motivo.Valor))
            .ForMember(d => d.Motivo, o => o.MapFrom(s => s.MotivoNombre))
            .ForMember(d => d.IdDestino, o => o.MapFrom(s => s.Destino == null ? (int?)null : s.Destino.IdEntidad))
            .ForMember(d => d.Destino, o => o.MapFrom(s => s.DestinoNombre))
            .ForMember(d => d.Responsable, o => o.MapFrom(s => s.ResponsableNombre))
            .ForMember(d => d.Estado, o => o.MapFrom(s => s.Estado.ToString()))
            .ForMember(d => d.EstadoRevision, o => o.MapFrom(s =>
                s.Estado == EstadoEnsamblePos.Aplicado || s.Estado == EstadoEnsamblePos.Completado
                    ? s.EstadoRevision.ToString()
                    : null))
            .ForMember(d => d.TipoMotivoRevision, o => o.MapFrom(s => s.TipoMotivoRevision.HasValue ? s.TipoMotivoRevision.Value.ToString() : null))
            .ForMember(d => d.TipoMotivoRevisionEtiqueta, o => o.MapFrom(s => s.TipoMotivoRevision.HasValue ? TipoMotivoRevisionTexto.Etiqueta(s.TipoMotivoRevision.Value) : null));
    }
}
