using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarHistorialRevision;

public sealed record HistorialRevisionItemDto
{
    public int IdEnsamblePos { get; init; }
    public int IdBodega { get; init; }
    public string Bodega { get; init; } = string.Empty;
    public DateTime Fecha { get; init; }
    public DateTime? FechaAplicado { get; init; }
    public string IdUsuarioMix3 { get; init; } = string.Empty;
    public int? IdUsuarioMix4 { get; init; }
    public string Usuario { get; init; } = string.Empty;
    public string? UsuarioEnvio { get; init; }
    public DateTime? FechaEnvio { get; init; }
    public string? UsuarioRevision { get; init; }
    public DateTime? FechaRevision { get; init; }
    public string? MotivoRechazo { get; init; }
    public bool AplicadoAutomatico { get; init; }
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
    public int? IdResponsable { get; init; }

    /// <summary>Nombre del responsable; nunca su código de empleado.</summary>
    public string? Responsable { get; init; }
}

public sealed record ResumenHistorialRevisionDto(
    int TotalAplicados,
    int TotalValidados,
    int TotalAutoAplicados,
    int TotalRechazados,
    decimal CostoAplicado)
{
    public static ResumenHistorialRevisionDto Vacio { get; } = new(0, 0, 0, 0, 0m);
}

public sealed record ListadoHistorialRevisionDto(
    int Pagina,
    int Tamano,
    int Total,
    IReadOnlyList<HistorialRevisionItemDto> Elementos,
    ResumenHistorialRevisionDto Resumen,
    IReadOnlyList<BodegaDto> DestinosAsignados,
    IReadOnlyList<BodegaDto> BodegasOrigen);

public sealed class HistorialRevisionFila
{
    public int IdEnsamblePos { get; set; }
    public int IdBodega { get; set; }
    public DateTime Fecha { get; set; }
    public DateTime? FechaAplicado { get; set; }
    public string IdUsuario { get; set; } = string.Empty;
    public int? IdUsuarioMix4 { get; set; }
    public string? IdUsuarioEnvio { get; set; }
    public DateTime? FechaEnvio { get; set; }
    public string? IdUsuarioRevision { get; set; }
    public DateTime? FechaRevision { get; set; }
    public string? MotivoRechazo { get; set; }
    public bool AplicadoAutomatico { get; set; }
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
    public int? IdResponsable { get; set; }

    public string Bodega { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string? UsuarioEnvio { get; set; }
    public string? UsuarioRevision { get; set; }
    public string? DestinoNombre { get; set; }
    public string? MotivoNombre { get; set; }
    public string? ResponsableNombre { get; set; }
}
