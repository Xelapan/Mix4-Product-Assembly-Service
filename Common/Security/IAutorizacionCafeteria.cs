using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Common.Security;

public interface IAutorizacionCafeteria
{
    Task ValidarBodegaAsync(int idBodega, CancellationToken ct = default);
    Task<EnsamblePos> CargarEnsamblePosAsync(int idEnsamblePos, CancellationToken ct = default);
    Task<IReadOnlyList<int>> ObtenerBodegasPermitidasAsync(CancellationToken ct = default);

    Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosAsync(int idEnsamblePos, CancellationToken ct = default);

    /// <summary>
    /// Lectura de solo lectura: permite el acceso a quien tiene la bodega de origen O a un revisor cuyo destino esté
    /// asignado y el ensamble esté <c>Completado</c> o <c>Aplicado</c>.
    /// </summary>
    Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosParaLecturaAsync(int idEnsamblePos, CancellationToken ct = default);

    Task ManejarConflictoConcurrenciaAsync(int idEnsamblePos, CancellationToken ct = default);

    /// <summary>El usuario tiene el rol de consulta de historial por destino; si no, <c>AccesoDenegadoException</c> (403).</summary>
    void ValidarRolRevision();

    /// <summary>Destinos permitidos asignados al usuario en Mix3 (o todos los destinos si no tiene asignaciones).</summary>
    Task<IReadOnlyList<int>> ObtenerDestinosAsignadosAsync(CancellationToken ct = default);

    /// <summary>
    /// Para leer un ensamble del historial por destino: exige el rol, que su destino esté asignado al usuario y que esté
    /// <c>Completado</c> o <c>Aplicado</c>.
    /// </summary>
    Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosParaHistorialRevisionAsync(int idEnsamblePos, CancellationToken ct = default);
}
