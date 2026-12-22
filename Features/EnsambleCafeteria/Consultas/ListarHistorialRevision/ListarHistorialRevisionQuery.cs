using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarHistorialRevision;

/// <summary>
/// Filtros del historial por destino (ensambles aplicados y completados de sus destinos asignados).
/// <paramref name="Destinos"/> vacío = todos los destinos asignados al usuario.
/// <paramref name="TipoFecha"/> elige la fecha que filtra y ordena por defecto: <c>creacion</c> o <c>aplicacion</c>.
/// </summary>
public sealed record ListarHistorialRevisionQuery(
    DateOnly? FechaInicio,
    DateOnly? FechaFin,
    int[]? Bodegas,
    int[]? Destinos,
    string? Estado,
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
    int Pagina = 1,
    int Tamano = 20,
    string TipoFecha = ListarHistorialRevisionQuery.TipoFechaCreacion,
    string? Responsable = null,
    string? OrdenarPor = null,
    string? Direccion = null) : IQuery<ListadoHistorialRevisionDto>
{
    public static readonly string[] CamposOrden =
    [
        "idEnsamblePos", "fecha", "fechaAplicado", "fechaCompletado",
        "bodega", "usuario", "usuarioAplico", "usuarioCompletado", "responsable",
        "motivo", "destino", "renglones", "costo", "estado"
    ];

    public bool Descendente => string.Equals(Direccion, "desc", StringComparison.OrdinalIgnoreCase);

    public const string TipoFechaCreacion = "creacion";
    public const string TipoFechaAplicacion = "aplicacion";
}
