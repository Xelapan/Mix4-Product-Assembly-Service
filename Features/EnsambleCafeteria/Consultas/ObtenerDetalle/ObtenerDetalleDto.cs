using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

/// <summary>
/// Detalle de un ensamble: los campos del listado (sin el conteo de renglones) más las observaciones
/// finales, la fecha de aplicación, el id del ensamble y los renglones con sus opciones.
/// </summary>
public record DetalleEnsamblePosDto
{
    public int IdEnsamblePos { get; init; }
    public int IdBodega { get; init; }
    public string Bodega { get; init; } = string.Empty;
    public DateTime Fecha { get; init; }
    public string IdUsuarioMix3 { get; init; } = string.Empty;
    public int? IdUsuarioMix4 { get; init; }
    public string Usuario { get; init; } = string.Empty;
    public int? IdMotivo { get; init; }
    public string? Motivo { get; init; }
    public int? IdDestino { get; init; }
    public string? Destino { get; init; }
    public decimal? Costo { get; init; }
    public string Estado { get; init; } = string.Empty;
    public int? IdEgreso { get; init; }
    public int? IdIngreso { get; init; }
    public int? IdRecepcion { get; init; }
    public int? IdEntrega { get; init; }
    public int? IdMovimientoMotivo { get; init; }
    public int? IdTrasladoEgreso { get; init; }
    public int? IdTrasladoIngreso { get; init; }
    public int? IdResponsable { get; init; }

    /// <summary>Nombre del responsable; nunca su código de empleado.</summary>
    public string? Responsable { get; init; }

    /// <summary>Observación final: nombre del motivo + « - » + texto (como la escribe la aplicación en los movimientos).</summary>
    public string Observaciones { get; init; } = string.Empty;

    /// <summary>Solo el texto que escribió el usuario (sin el motivo); vacío si no hay. Sirve para editar el encabezado.</summary>
    public string ObservacionTexto { get; init; } = string.Empty;
    public DateTime? FechaAplicado { get; init; }
    public int? IdEnsamble { get; init; }

    /// <summary>Quien envió el ensamble a revisión y cuándo; <c>null</c> si nunca se envió.</summary>
    public string? UsuarioEnvio { get; init; }
    public DateTime? FechaEnvio { get; init; }
    public string? UsuarioAplico { get; init; }
    public string? UsuarioCompletado { get; init; }
    public DateTime? FechaCompletado { get; init; }
    public string? EstadoRevision { get; init; }
    public string? TipoMotivoRevision { get; init; }
    public string? TipoMotivoRevisionEtiqueta { get; init; }

    /// <summary>Quien lo revisó (aceptó u observó) y cuándo.</summary>
    public string? UsuarioRevision { get; init; }
    public DateTime? FechaRevision { get; init; }

    /// <summary>Motivo del último rechazo; se conserva mientras el ensamble siga en borrador.</summary>
    public string? MotivoRechazo { get; init; }
    public bool AplicadoAutomatico { get; init; }

    /// <summary>Hora límite del destino (o del próximo intento de auto-aplicación); <c>null</c> fuera de revisión.</summary>
    public DateTime? FechaLimite { get; init; }
    public IReadOnlyList<RenglonDetalleDto> Renglones { get; init; } = [];
}

public sealed record RenglonDetalleDto
{
    public int IdRenglon { get; init; }
    public int IdPlatillo { get; init; }
    public string Platillo { get; init; } = string.Empty;
    public decimal Cantidad { get; init; }

    /// <summary>
    /// Costo del renglón: cantidad × costo unitario del platillo y de cada opción, según las líneas del ingreso; null si
    /// el ensamble no está aplicado o falta la línea de algún artículo.
    /// </summary>
    public decimal? Costo { get; init; }
    public IReadOnlyList<OpcionDetalleDto> Opciones { get; init; } = [];
}

public sealed record OpcionDetalleDto
{
    public string IdOpcionTipo { get; init; } = string.Empty;

    /// <summary>Nombre del tipo de opción (p. ej. «Guarnicion 1»); el id si no se encuentra.</summary>
    public string OpcionTipo { get; init; } = string.Empty;
    public int IdArticulo { get; init; }
    public string Articulo { get; init; } = string.Empty;
}

/// <summary>
/// Fila de lectura del detalle: encabezado con los objetos de valor completos y los renglones con sus
/// opciones, en una sola consulta. Los nombres los completa el handler y se mapea en memoria a <see cref="DetalleEnsamblePosDto"/>.
/// </summary>
public sealed class DetalleEnsamblePosFila
{
    public int IdEnsamblePos { get; set; }
    public int IdBodega { get; set; }
    public DateTime Fecha { get; set; }
    public string IdUsuario { get; set; } = string.Empty;
    public int? IdUsuarioMix4 { get; set; }
    public EstadoEnsamblePos Estado { get; set; }
    public Motivo? Motivo { get; set; }
    public BodegaDestino? Destino { get; set; }
    public Observacion Observacion { get; set; } = Observacion.Vacia;
    public decimal? Costo { get; set; }
    public int? IdEgreso { get; set; }
    public int? IdIngreso { get; set; }
    public int? IdRecepcion { get; set; }
    public int? IdEntrega { get; set; }
    public int? IdMovimientoMotivo { get; set; }
    public int? IdTrasladoEgreso { get; set; }
    public int? IdTrasladoIngreso { get; set; }
    public int? IdResponsable { get; set; }
    public int? IdEnsamble { get; set; }
    public DateTime? FechaAplicado { get; set; }
    public string? IdUsuarioEnvio { get; set; }
    public DateTime? FechaEnvio { get; set; }
    public string? IdUsuarioAplico { get; set; }
    public string? IdUsuarioCompletado { get; set; }
    public DateTime? FechaCompletado { get; set; }
    public EstadoRevision EstadoRevision { get; set; }
    public TipoMotivoRevision? TipoMotivoRevision { get; set; }
    public string? IdUsuarioRevision { get; set; }
    public DateTime? FechaRevision { get; set; }
    public string? MotivoRechazo { get; set; }
    public bool AplicadoAutomatico { get; set; }
    public DateTime? FechaProximoIntento { get; set; }
    public List<RenglonDetalleFila> Renglones { get; set; } = [];

    public string? UsuarioEnvio { get; set; }
    public string? UsuarioAplico { get; set; }
    public string? UsuarioCompletado { get; set; }
    public string? UsuarioRevision { get; set; }
    public string Bodega { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string? DestinoNombre { get; set; }
    public string? MotivoNombre { get; set; }
    public string? ResponsableNombre { get; set; }

    /// <summary>Solo el texto escrito por el usuario (sin el motivo); vacío si no hay observación.</summary>
    public string ObservacionTexto => Observacion?.Texto?.Trim() ?? string.Empty;

    /// <summary>
    /// Motivo + « - » + texto; solo el motivo o solo el texto si falta el otro; vacío si faltan los dos (misma regla que el
    /// ensamble al aplicar, sin instanciarlo).
    /// </summary>
    public string ObservacionFinal
    {
        get
        {
            var texto = Observacion?.Texto?.Trim();
            var motivo = MotivoNombre ?? Motivo?.Nombre;
            if (!string.IsNullOrEmpty(motivo) && !string.IsNullOrEmpty(texto)) return $"{motivo} - {texto}";
            if (!string.IsNullOrEmpty(motivo)) return motivo;
            return string.IsNullOrEmpty(texto) ? string.Empty : texto;
        }
    }
}

public sealed class RenglonDetalleFila
{
    public int IdRenglon { get; set; }
    public int IdPlatillo { get; set; }
    public Cantidad Cantidad { get; set; }
    public Monto? Costo { get; set; }
    public List<OpcionDetalleFila> Opciones { get; set; } = [];

    public string Platillo { get; set; } = string.Empty;
}

public sealed class OpcionDetalleFila
{
    public string IdOpcionTipo { get; set; } = string.Empty;
    public int IdArticulo { get; set; }

    public string Articulo { get; set; } = string.Empty;
    public string OpcionTipo { get; set; } = string.Empty;
}
