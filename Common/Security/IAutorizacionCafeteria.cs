using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Common.Security;

public interface IAutorizacionCafeteria
{
    Task ValidarBodegaAsync(int idBodega, CancellationToken ct = default);
    Task<EnsamblePos> CargarEnsamblePosAsync(int idEnsamblePos, CancellationToken ct = default);
    Task<IReadOnlyList<int>> ObtenerBodegasPermitidasAsync(CancellationToken ct = default);

    Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosAsync(int idEnsamblePos, CancellationToken ct = default);

    Task ManejarConflictoConcurrenciaAsync(int idEnsamblePos, CancellationToken ct = default);

    /// <summary>El usuario tiene el rol de revisión; si no, <c>AccesoDenegadoException</c> (403).</summary>
    void ValidarRolRevision();

    /// <summary>Destinos asignados al usuario (<c>Gen_BusquedaBodegas</c>, tipo de búsqueda 4): los que puede revisar.</summary>
    Task<IReadOnlyList<int>> ObtenerDestinosAsignadosAsync(CancellationToken ct = default);

    /// <summary>
    /// Para leer un ensamble en revisión: exige el rol, que su destino esté asignado al usuario y que esté En revisión; si no,
    /// es «no encontrado». Devuelve la bodega de origen, que el revisor no necesita tener asignada.
    /// </summary>
    Task<int> ValidarEnsamblePosParaRevisionAsync(int idEnsamblePos, CancellationToken ct = default);

    /// <summary>
    /// Para leer un ensamble del historial de revisión (aplicado o rechazado): exige el rol, que su destino esté asignado
    /// al usuario y que haya pasado por revisión (Aplicado o Borrador con <c>FechaRevision != null</c>); si no, es «no encontrado».
    /// </summary>
    Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosParaHistorialRevisionAsync(int idEnsamblePos, CancellationToken ct = default);

    /// <summary>
    /// Carga el ensamble para revisarlo: exige el rol de revisión y que su destino esté entre los asignados al usuario, sin
    /// importar la bodega de origen. Un ensamble inexistente o de otro destino es «no encontrado».
    /// </summary>
    Task<EnsamblePos> CargarEnsamblePosParaRevisionAsync(int idEnsamblePos, CancellationToken ct = default);
}
