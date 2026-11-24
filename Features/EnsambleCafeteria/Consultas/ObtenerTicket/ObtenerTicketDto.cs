namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerTicket;

/// <summary>Ticket listo para imprimir: una línea de texto por renglón de papel, ninguna mayor que <see cref="Ancho"/>.</summary>
public sealed record TicketDto(int Ancho, IReadOnlyList<string> Lineas);
