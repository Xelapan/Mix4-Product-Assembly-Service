using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarHistorialRevision;

/// <summary>
/// Filtros del historial de revisión del revisor (ensambles aplicados o rechazados de sus destinos asignados).
/// <paramref name="Destinos"/> vacío = todos los destinos asignados al usuario.
/// <paramref name="TipoFecha"/> elige la fecha que filtra y ordena por defecto: <c>revision</c>, <c>creacion</c>,
/// <c>envio</c> o <c>aplicacion</c>.
/// </summary>
public sealed record ListarHistorialRevisionQuery(
    DateOnly? FechaInicio,
    DateOnly? FechaFin,
    int[]? Bodegas,
    int[]? Destinos,
    string? Estado,
    bool? AplicadoAutomatico,
    int? IdEnsamblePos,
    string? IdUsuarioMix3,
    int? IdUsuarioMix4,
    int? IdMotivo,
    int? IdDestino,
    int? RenglonesMin,
    int? RenglonesMax,
    decimal? CostoMin,
    decimal? CostoMax,
    int? IdMovimiento,
    string? Usuario,
    string? UsuarioRevision,
    int Pagina = 1,
    int Tamano = 20,
    string TipoFecha = ListarHistorialRevisionQuery.TipoFechaRevision,
    string? Responsable = null,
    string? OrdenarPor = null,
    string? Direccion = null) : IQuery<ListadoHistorialRevisionDto>
{
    public static readonly string[] CamposOrden =
    [
        "idEnsamblePos", "fecha", "fechaEnvio", "fechaRevision", "fechaAplicado",
        "bodega", "usuario", "usuarioEnvio", "usuarioRevision", "responsable",
        "motivo", "destino", "renglones", "costo", "estado", "aplicadoAutomatico"
    ];

    public bool Descendente => string.Equals(Direccion, "desc", StringComparison.OrdinalIgnoreCase);

    public const string TipoFechaRevision = "revision";
    public const string TipoFechaCreacion = "creacion";
    public const string TipoFechaEnvio = "envio";
    public const string TipoFechaAplicacion = "aplicacion";
}
