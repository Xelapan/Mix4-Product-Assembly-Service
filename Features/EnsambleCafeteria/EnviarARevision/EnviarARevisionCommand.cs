using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EnviarARevision;

/// <summary>
/// La cafetería envía el borrador al destino para que lo valide. Quién envía y cuándo los pone el servidor; el responsable ya
/// debe estar guardado en el borrador.
/// </summary>
public sealed record EnviarARevisionCommand(int IdEnsamblePos) : ICommand;
