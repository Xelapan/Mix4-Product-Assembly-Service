using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

/// <summary>Reglas de negocio de un renglón, compartidas por el agregado y la vista previa.</summary>
public static class ReglasRenglon
{
    public static void Validar(int idPlatillo, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config)
    {
        if (!config.EsPlatoFuerte)
            throw new ReglaNegocioException($"El platillo {idPlatillo} no es un plato fuerte válido.");

        var tiposDuplicados = opciones
            .GroupBy(o => o.IdOpcionTipo, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (tiposDuplicados.Count > 0)
            throw new ReglaNegocioException("No se permite más de una opción por tipo de opción.");

        foreach (var opcion in opciones)
        {
            if (!config.PermiteOpcion(opcion.IdOpcionTipo, opcion.IdArticulo))
                throw new ReglaNegocioException($"La opción {opcion.IdArticulo} no está configurada para el tipo {opcion.IdOpcionTipo} en el platillo {idPlatillo}.");
        }
    }
}
