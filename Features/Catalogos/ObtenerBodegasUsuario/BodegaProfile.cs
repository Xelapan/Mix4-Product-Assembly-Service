using AutoMapper;
using mix4_product_assembly_service.Common.Presentacion;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;

public class BodegaProfile : Profile
{
    public BodegaProfile()
    {
        CreateMap<BodegaUsuarioFila, BodegaDto>();
        CreateMap<Entidad, BodegaDto>();
    }
}

public sealed record BodegaDto(int IdEntidad, string? Nombre, string? Codigo);

internal static class BodegaDtoExtensiones
{
    /// <summary>
    /// <c>Codigo</c> con el texto a mostrar (código en mayúscula o, sin código, el nombre en mayúscula) y la lista
    /// ordenada por ese texto. Se hace en memoria porque el catálogo es pequeño y el reemplazo por nombre no es parte del esquema.
    /// </summary>
    public static IReadOnlyList<BodegaDto> ParaMostrar(this IEnumerable<BodegaDto> bodegas) =>
        [.. bodegas
            .Select(b => b with { Codigo = CodigoEntidad.Mostrar(b.Codigo, b.Nombre) })
            .OrderBy(b => b.Codigo, StringComparer.Ordinal)
            .ThenBy(b => b.IdEntidad)];
}
