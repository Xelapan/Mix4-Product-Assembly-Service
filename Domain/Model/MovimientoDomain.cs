using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Model;

/// <summary>Efecto del movimiento sobre la existencia de <see cref="MovimientoDomain.IdBodega"/>.</summary>
public enum SentidoMovimiento
{
    Entrada,
    Salida
}

/// <summary>
/// Movimiento de inventario que se escribe al aplicar un ensamble:
/// egreso (23), ingreso (22), recepción (50), entrega (51) y el movimiento del motivo en el destino. La observación es la que arma el que lo crea; costo y precio
/// pueden ser 0.00000, la cantidad debe ser mayor que cero y cada artículo aparece en un solo renglón.
/// </summary>
public sealed class MovimientoDomain
{
    public int IdMovInventario { get; private set; }
    public DateTime Fecha { get; private set; }

    /// <summary>Bodega cuya existencia se mueve.</summary>
    public int IdBodega { get; private set; }

    /// <summary>Contraparte: la propia cafetería en 23/22, el origen en 50 y el destino en 51.</summary>
    public int IdEntidad { get; private set; }
    public int IdTipoMov { get; private set; }
    public SentidoMovimiento Sentido { get; private set; }
    public int Estado { get; private set; } = 1;
    public string Observaciones { get; private set; } = string.Empty;
    public Guid IdUsuario { get; private set; }
    public bool Reclasificado { get; private set; }
    public Monto TotalCosto { get; private set; } = Monto.Cero;
    public Monto TotalPrecio { get; private set; } = Monto.Cero;

    private readonly List<DetalleMovimientoDomain> _renglones = [];
    public IReadOnlyCollection<DetalleMovimientoDomain> Renglones => _renglones.AsReadOnly();

    private MovimientoDomain() { }

    private MovimientoDomain(DateTime fecha, int idBodega, int idEntidad, int idTipoMov, SentidoMovimiento sentido,
                       string? observacion, Guid idUsuario)
    {
        Fecha = fecha;
        IdBodega = idBodega;
        IdEntidad = idEntidad;
        IdTipoMov = idTipoMov;
        Sentido = sentido;
        Observaciones = observacion ?? string.Empty;
        IdUsuario = idUsuario;
    }

    /// <summary>Egreso de materias primas: sale de la cafetería, que es también la entidad.</summary>
    public static MovimientoDomain EnsambleEgreso(DateTime fecha, int idBodega, string? observacion, Guid idUsuario, int idTipoMov) =>
        new(fecha, idBodega, idBodega, idTipoMov, SentidoMovimiento.Salida, observacion, idUsuario);

    /// <summary>Ingreso de los ítems ensamblados: entra a la cafetería, que es también la entidad.</summary>
    public static MovimientoDomain EnsambleIngreso(DateTime fecha, int idBodega, string? observacion, Guid idUsuario, int idTipoMov) =>
        new(fecha, idBodega, idBodega, idTipoMov, SentidoMovimiento.Entrada, observacion, idUsuario);

    /// <summary>Recepción en el destino (su vista): entra al destino, con la cafetería de origen como entidad.</summary>
    public static MovimientoDomain RecepcionProducto(DateTime fecha, int idDestino, int idOrigen, string? observacion, Guid idUsuario, int idTipoMov) =>
        new(fecha, idDestino, idOrigen, idTipoMov, SentidoMovimiento.Entrada, observacion, idUsuario);

    /// <summary>Entrega desde la cafetería (su vista): sale de la cafetería, con el destino como entidad.</summary>
    public static MovimientoDomain EntregaProducto(DateTime fecha, int idOrigen, int idDestino, string? observacion, Guid idUsuario, int idTipoMov) =>
        new(fecha, idOrigen, idDestino, idTipoMov, SentidoMovimiento.Salida, observacion, idUsuario);

    /// <summary>Traslado de salida desde panadería hermana hacia la cafetería.</summary>
    public static MovimientoDomain TrasladoEgreso(DateTime fecha, int idPanaderia, int idCafeteria, string? observacion, Guid idUsuario, int idTipoMov) =>
        new(fecha, idPanaderia, idCafeteria, idTipoMov, SentidoMovimiento.Salida, observacion, idUsuario);

    /// <summary>Traslado de entrada hacia la cafetería desde su panadería hermana.</summary>
    public static MovimientoDomain TrasladoIngreso(DateTime fecha, int idCafeteria, int idPanaderia, string? observacion, Guid idUsuario, int idTipoMov) =>
        new(fecha, idCafeteria, idPanaderia, idTipoMov, SentidoMovimiento.Entrada, observacion, idUsuario);

    /// <summary>
    /// Movimiento del motivo en el destino (bodega y entidad son el destino). El sentido lo dicta el factor del tipo de
    /// movimiento, que el dominio no lee: lo recibe ya resuelto.
    /// </summary>
    public static MovimientoDomain MovimientoMotivo(DateTime fecha, int idDestino, string? observacion, Guid idUsuario, int idTipoMov, SentidoMovimiento sentido) =>
        new(fecha, idDestino, idDestino, idTipoMov, sentido, observacion, idUsuario);

    /// <summary>
    /// Agrega un renglón y acumula los totales: Σ A5(cantidad × costo) y Σ A5(cantidad × precio).
    /// </summary>
    /// <exception cref="ReglaNegocioException">Cantidad no mayor que cero, costo o precio negativos, o artículo repetido.</exception>
    public void IncluirRenglon(int idArticulo, Cantidad cantidad, Monto precio, Monto costo)
    {
        if (cantidad.Valor <= 0)
            throw new ReglaNegocioException($"Cantidad inválida para el artículo {idArticulo}.");
        if (costo.Valor < 0)
            throw new ReglaNegocioException($"El costo del artículo {idArticulo} no puede ser negativo.");
        if (precio.Valor < 0)
            throw new ReglaNegocioException($"El precio del artículo {idArticulo} no puede ser negativo.");
        if (_renglones.Any(r => r.IdArticulo == idArticulo))
            throw new ReglaNegocioException($"El artículo {idArticulo} ya está en el movimiento.");

        _renglones.Add(new DetalleMovimientoDomain(idArticulo, cantidad, precio, costo));

        TotalCosto += Monto.De(cantidad, costo);
        TotalPrecio += Monto.De(cantidad, precio);
    }
}
