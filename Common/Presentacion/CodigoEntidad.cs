namespace mix4_product_assembly_service.Common.Presentacion;

/// <summary>
/// Texto con el que se muestran las bodegas y los destinos (<c>Gen_Entidad</c>): el código en mayúscula y sin
/// espacios a los lados o, si la entidad no tiene código, su nombre con el mismo formato.
/// </summary>
public static class CodigoEntidad
{
    /// <summary>Código (o nombre, si no hay código) en mayúscula; <c>null</c> si ninguno de los dos tiene texto.</summary>
    public static string? Mostrar(string? codigo, string? nombre) =>
        EnMayuscula(codigo) ?? EnMayuscula(nombre);

    private static string? EnMayuscula(string? texto)
    {
        var recortado = texto?.Trim();
        return string.IsNullOrEmpty(recortado) ? null : recortado.ToUpperInvariant();
    }
}
