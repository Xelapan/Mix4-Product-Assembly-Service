namespace mix4_product_assembly_service.Common.Security;

public interface IUsuarioActual
{
    string IdUsuarioMix3 { get; }
    string Nombre { get; }

    /// <summary>
    /// Id de usuario de Mix4 (claim <c>nameidentifier</c> del token): <c>null</c> si el token no lo trae. La
    /// implementación por defecto devuelve <c>null</c> para no obligar a los dobles de prueba existentes a declararlo.
    /// </summary>
    int? IdUsuarioMix4 => null;

    /// <summary>La sesión trae el rol indicado. La implementación por defecto responde <c>false</c>, igual que el id de Mix4.</summary>
    bool TieneRol(string rol) => false;
}
