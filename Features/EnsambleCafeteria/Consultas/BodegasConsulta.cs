using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas;

/// <summary>
/// Bodegas sobre las que consulta el usuario: sin bodegas pedidas, todas las asignadas; si pide
/// alguna que no tiene asignada, se rechaza con 403 en lugar de omitirla en silencio.
/// </summary>
internal static class BodegasConsulta
{
    public static async Task<IReadOnlyList<int>> ResolverAsync(
        IReadOnlyCollection<int>? pedidas, IAutorizacionCafeteria autorizacion, CancellationToken ct)
    {
        var asignadas = await autorizacion.ObtenerBodegasPermitidasAsync(ct);
        if (pedidas is null || pedidas.Count == 0)
            return asignadas;

        var distintas = pedidas.Distinct().ToList();
        var ajena = distintas.FirstOrDefault(id => !asignadas.Contains(id));
        if (ajena != 0)
            throw new AccesoDenegadoException($"No tiene permisos sobre la bodega {ajena}.");

        return distintas;
    }
}
