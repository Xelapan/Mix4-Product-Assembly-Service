using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarPorRevisar;

/// <summary>
/// Los ensambles En revisión de los destinos asignados al usuario, sin filtro de fechas: es lo único que el revisor tiene
/// pendiente. Exige el rol de revisión.
/// </summary>
public sealed record ListarPorRevisarQuery : IQuery<IReadOnlyList<PorRevisarDto>>;

/// <summary>
/// Una fila de «Por revisar»: casi los campos del listado, con el costo total estimado (todavía no hay ingreso), la fecha de envío
/// y la hora límite. El responsable va solo por nombre.
/// </summary>
public sealed record PorRevisarDto
{
    public int IdEnsamblePos { get; init; }
    public DateTime Fecha { get; init; }
    public DateTime? FechaEnvio { get; init; }

    /// <summary>Hora límite del destino; después de ella el ensamble se aplica solo.</summary>
    public DateTime? FechaLimite { get; init; }
    public int IdBodega { get; init; }
    public string Bodega { get; init; } = string.Empty;
    public string IdUsuarioMix3 { get; init; } = string.Empty;
    public string Usuario { get; init; } = string.Empty;
    public string? UsuarioEnvio { get; init; }
    public int? IdMotivo { get; init; }
    public string? Motivo { get; init; }
    public int? IdDestino { get; init; }
    public string? Destino { get; init; }
    public int Renglones { get; init; }
    public decimal? Costo { get; init; }
    public int? IdResponsable { get; init; }

    /// <summary>Nombre del responsable; nunca su código de empleado.</summary>
    public string? Responsable { get; init; }
}
