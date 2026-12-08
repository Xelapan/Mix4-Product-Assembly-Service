using mix4_product_assembly_service.Domain.EnsamblePos;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarEnsamblesPos;

/// <summary>
/// Una fila del listado. <see cref="Usuario"/> es el nombre de Mix3 o, si no se encuentra, el id;
/// <see cref="Costo"/> es el <c>TotalCosto</c> del ingreso y es <c>null</c> en un borrador.
/// </summary>
public sealed record EnsamblePosListadoDto
{
    public int IdEnsamblePos { get; init; }
    public int IdBodega { get; init; }
    public string Bodega { get; init; } = string.Empty;
    public DateTime Fecha { get; init; }

    /// <summary>Momento en que se aplicó; <c>null</c> en un borrador.</summary>
    public DateTime? FechaAplicado { get; init; }
    public string IdUsuarioMix3 { get; init; } = string.Empty;
    public int? IdUsuarioMix4 { get; init; }
    public string Usuario { get; init; } = string.Empty;
    public int? IdMotivo { get; init; }
    public string? Motivo { get; init; }
    public int? IdDestino { get; init; }
    public string? Destino { get; init; }
    public int Renglones { get; init; }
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
    public string? EstadoRevision { get; init; }
    public string? TipoMotivoRevision { get; init; }
    public string? TipoMotivoRevisionEtiqueta { get; init; }
    public string? MotivoRechazo { get; init; }
    public string? UsuarioRevision { get; init; }
    public DateTime? FechaRevision { get; init; }
    public string? UsuarioAplico { get; init; }
    public DateTime? FechaCompletado { get; init; }
    public string? UsuarioCompletado { get; init; }
}

/// <summary>
/// Página de resultados con el total de filas que cumplen los filtros y el <see cref="Resumen"/> de todo el filtro,
/// no solo de la página.
/// </summary>
public sealed record ListadoEnsamblesPosDto(
    int Pagina, int Tamano, int Total, IReadOnlyList<EnsamblePosListadoDto> Elementos, ResumenListadoDto Resumen);

/// <summary>
/// Borradores, aplicados y completados del filtro completo; <see cref="CostoAplicado"/> suma el costo del ingreso de los aplicados.
/// </summary>
public sealed record ResumenListadoDto(
    int TotalBorradores,
    int TotalAplicados,
    decimal CostoAplicado,
    int TotalCompletados = 0)
{
    public static ResumenListadoDto Vacio { get; } = new(0, 0, 0m);
}

/// <summary>
/// Fila de lectura del listado: el ensamble con sus objetos de valor completos (<see cref="Motivo"/>,
/// <see cref="Destino"/>) más el costo del ingreso y el conteo de renglones, que salen de la misma consulta. Los nombres
/// (<see cref="Bodega"/>, <see cref="Usuario"/>, <see cref="DestinoNombre"/>, <see cref="MotivoNombre"/>) los completa el
/// handler con una consulta por página y después se mapea a <see cref="EnsamblePosListadoDto"/> en memoria.
/// </summary>
public sealed class EnsamblePosListadoFila
{
    public int IdEnsamblePos { get; set; }
    public int IdBodega { get; set; }
    public DateTime Fecha { get; set; }
    public DateTime? FechaAplicado { get; set; }
    public string IdUsuario { get; set; } = string.Empty;
    public int? IdUsuarioMix4 { get; set; }
    public EstadoEnsamblePos Estado { get; set; }
    public Motivo? Motivo { get; set; }
    public BodegaDestino? Destino { get; set; }
    public int Renglones { get; set; }
    public decimal? Costo { get; set; }
    public int? IdEgreso { get; set; }
    public int? IdIngreso { get; set; }
    public int? IdRecepcion { get; set; }
    public int? IdEntrega { get; set; }
    public int? IdMovimientoMotivo { get; set; }
    public int? IdTrasladoEgreso { get; set; }
    public int? IdTrasladoIngreso { get; set; }
    public int? IdResponsable { get; set; }
    public EstadoRevision EstadoRevision { get; set; }
    public TipoMotivoRevision? TipoMotivoRevision { get; set; }
    public string? MotivoRechazo { get; set; }
    public string? IdUsuarioRevision { get; set; }
    public DateTime? FechaRevision { get; set; }
    public string? IdUsuarioAplico { get; set; }
    public DateTime? FechaCompletado { get; set; }
    public string? IdUsuarioCompletado { get; set; }

    public string Bodega { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string? UsuarioRevision { get; set; }
    public string? UsuarioAplico { get; set; }
    public string? UsuarioCompletado { get; set; }
    public string? DestinoNombre { get; set; }
    public string? MotivoNombre { get; set; }
    public string? ResponsableNombre { get; set; }
}
