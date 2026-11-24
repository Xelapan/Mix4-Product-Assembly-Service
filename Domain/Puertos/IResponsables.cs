namespace mix4_product_assembly_service.Domain.Puertos;

/// <summary>Empleado que responde por un ensamble: el id de su entidad es lo único que se guarda en el ensamble.</summary>
public sealed record Responsable(int IdEntidad, string Nombre);

/// <summary>Búsqueda del responsable de un ensamble: solo entidades de tipo empleado y de alta.</summary>
public interface IResponsables
{
    /// <summary>
    /// El empleado de alta cuyo código (sin espacios en los extremos) coincide con <paramref name="codigoEmpleado"/>;
    /// <c>null</c> si no hay. Con varias coincidencias, la de mayor id.
    /// </summary>
    Task<Responsable?> BuscarPorCodigoAsync(string codigoEmpleado, CancellationToken ct);

    /// <summary>El empleado de alta con ese id de entidad; <c>null</c> si no existe, es de otro tipo o se dio de baja.</summary>
    Task<Responsable?> BuscarPorIdAsync(int idEntidad, CancellationToken ct);
}
