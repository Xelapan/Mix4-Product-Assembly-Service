using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerTicket;

/// <summary>Ticket de un ensamble aplicado o en borrador.</summary>
public sealed record ObtenerTicketQuery(int IdEnsamblePos) : IQuery<TicketDto>;
