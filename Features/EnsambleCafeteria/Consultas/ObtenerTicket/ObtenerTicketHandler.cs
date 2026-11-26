using MediatR;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerTicket;

/// <summary>
/// Arma el ticket a partir del detalle (misma autorización y lectura que <see cref="ObtenerDetalleQuery"/>), tanto de
/// un ensamble aplicado como de un borrador. El ancho y el encabezado se leen de configuración en cada solicitud para
/// que cambiar de impresora o de nombre no requiera reiniciar.
/// </summary>
public class ObtenerTicketHandler(IMediator mediator, IConfiguration configuration)
    : IRequestHandler<ObtenerTicketQuery, TicketDto>
{
    private const int AnchoPorDefecto = 40;
    private const int AnchoMinimo = 16;

    public async Task<TicketDto> Handle(ObtenerTicketQuery request, CancellationToken ct)
    {
        var detalle = await mediator.Send(new ObtenerDetalleQuery(request.IdEnsamblePos), ct);

        if (!string.Equals(detalle.Estado, nameof(Domain.EnsamblePos.EstadoEnsamblePos.Completado), StringComparison.OrdinalIgnoreCase)
            && !string.Equals(detalle.Estado, nameof(Domain.EnsamblePos.EstadoEnsamblePos.Aplicado), StringComparison.OrdinalIgnoreCase))
        {
            throw new Domain.Comun.ReglaNegocioException("Solo se pueden imprimir ensambles completados o aplicados.");
        }

        if (detalle.IdResponsable is null)
        {
            throw new Domain.Comun.ReglaNegocioException("Solo se pueden imprimir ensambles con responsable asignado.");
        }

        var ancho = LeerAncho();
        return new TicketDto(ancho, FormateadorTicket.Formatear(detalle, ancho, LeerEncabezado()));
    }

    /// <summary>Un ancho ausente, ilegible o demasiado angosto para partir palabras vuelve al de la TM-U220.</summary>
    private int LeerAncho() =>
        int.TryParse(configuration["Ticket:Ancho"], out var ancho) && ancho >= AnchoMinimo ? ancho : AnchoPorDefecto;

    /// <summary>Las líneas en blanco se ignoran; sin ninguna, el formateador usa su encabezado por defecto.</summary>
    private string[] LeerEncabezado() =>
        (configuration.GetSection("Ticket:Encabezado").Get<string[]>() ?? [])
        .Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
}
