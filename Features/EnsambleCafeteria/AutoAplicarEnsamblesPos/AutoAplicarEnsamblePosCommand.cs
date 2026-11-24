using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;

/// <summary>
/// Aplica solo un ensamble En revisión cuyo plazo venció, a nombre del usuario de sistema. Es un comando interno: no tiene
/// endpoint ni sesión, lo envía únicamente el servicio en segundo plano, y valida las mismas reglas que una validación del destino.
/// Si el ensamble ya no está En revisión o todavía no vence, no hace nada.
/// </summary>
public sealed record AutoAplicarEnsamblePosCommand(int IdEnsamblePos) : ICommand;

/// <summary>
/// Mueve el siguiente intento a la hora límite del día siguiente cuando una auto-aplicación falló. Solo actúa si el ensamble
/// sigue En revisión: si otro ya lo validó o rechazó, no lo pisa. También es interno.
/// </summary>
public sealed record PosponerAutoAplicacionCommand(int IdEnsamblePos) : ICommand;
