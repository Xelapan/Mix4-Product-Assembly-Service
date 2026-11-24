using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.ValidarEnsamblePos;

/// <summary>
/// El destino valida el ensamble en revisión y se aplica: fecha, usuario y tipos de movimiento los pone el servidor. No
/// lleva código de empleado: el responsable ya quedó guardado al enviar a revisión.
/// </summary>
public sealed record ValidarEnsamblePosCommand(int IdEnsamblePos) : ICommand<ValidarEnsamblePosDto>;
