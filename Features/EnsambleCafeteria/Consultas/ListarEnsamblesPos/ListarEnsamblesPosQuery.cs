using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarEnsamblesPos;

/// <summary>
/// Filtros del listado de ensambles. <paramref name="Bodegas"/> vacío = todas las
/// bodegas asignadas al usuario. <paramref name="IdUsuarioMix3"/> viaja como texto y el validador exige un Guid.
/// El rango de fechas es inclusivo: <c>fechaInicio ≤ Fecha &lt; fechaFin + 1 día</c>.
/// <paramref name="Usuario"/> es un texto que debe estar contenido en el nombre de usuario de Mix3 del creador.
/// <paramref name="TipoFecha"/> elige la fecha que filtra y ordena: <c>creacion</c> (<c>Fecha</c>) o <c>aplicacion</c> (<c>FechaAplicado</c>).
/// <paramref name="Responsable"/> es un texto contenido en el nombre del responsable (sin distinguir mayúsculas).
/// <paramref name="OrdenarPor"/> y <paramref name="Direccion"/> (<c>asc</c> por defecto o <c>desc</c>) eligen el orden; los nombres se
/// ordenan por su texto y los valores nulos quedan siempre al final.
/// </summary>
public sealed record ListarEnsamblesPosQuery(
    DateOnly? FechaInicio,
    DateOnly? FechaFin,
    int[]? Bodegas,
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
    string TipoFecha = ListarEnsamblesPosQuery.TipoFechaCreacion,
    string? Responsable = null,
    string? OrdenarPor = null,
    string? Direccion = null,
    string? EstadoRevision = null) : IQuery<ListadoEnsamblesPosDto>
{
    public static readonly string[] CamposOrden =
    [
        "idEnsamblePos", "fecha", "fechaAplicado", "bodega", "usuario", "responsable",
        "motivo", "destino", "renglones", "costo", "estado"
    ];

    public bool Descendente => string.Equals(Direccion, "desc", StringComparison.OrdinalIgnoreCase);

    public const string TipoFechaCreacion = "creacion";
    public const string TipoFechaAplicacion = "aplicacion";

    public bool PorAplicacion => string.Equals(TipoFecha, TipoFechaAplicacion, StringComparison.OrdinalIgnoreCase);
}
