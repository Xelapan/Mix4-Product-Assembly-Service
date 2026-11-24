using mix4_product_assembly_service.Domain.Model;

namespace mix4_product_assembly_service.Domain.Puertos;

/// <summary>
/// Escritura de los movimientos de inventario y del registro <c>Pro_Ensamble</c> de MIX3 al aplicar un ensamble.
/// Todo ocurre en la transacción ambiente del comando.
/// </summary>
public interface IMovimientosInventario
{
    /// <summary>
    /// El destino existe, está dado de alta, es de un tipo permitido y es distinto de la cafetería.
    /// </summary>
    /// <exception cref="Comun.ReglaNegocioException">El destino no cumple alguna condición.</exception>
    Task ValidarDestinoAsync(int idDestino, int idCafeteria, CancellationToken ct);

    /// <summary>
    /// Sentido del movimiento del motivo según el factor de su tipo de movimiento: negativo es salida y positivo entrada.
    /// </summary>
    /// <exception cref="Comun.ReglaNegocioException">El tipo no existe, está dado de baja o su factor es 0.</exception>
    Task<SentidoMovimiento> ObtenerSentidoMotivoAsync(int idMotivo, CancellationToken ct);

    /// <summary>
    /// Inserta el movimiento con su detalle, mueve las existencias de su bodega (bloqueándolas antes) y registra en la
    /// bitácora las que queden negativas. Devuelve el <c>IdMovInventario</c>.
    /// </summary>
    Task<int> RegistrarAsync(MovimientoDomain movimiento, CancellationToken ct);

    /// <summary>Inserta el ensamble que une el ingreso con el egreso. Devuelve el <c>IdEnsamble</c>.</summary>
    Task<int> RegistrarEnsambleAsync(int idIngreso, int idEgreso, CancellationToken ct);
}
