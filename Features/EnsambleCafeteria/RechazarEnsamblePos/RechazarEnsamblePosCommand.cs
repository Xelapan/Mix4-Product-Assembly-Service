using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.RechazarEnsamblePos;

/// <summary>
/// El destino rechaza el ensamble en revisión y lo devuelve a la cafetería como borrador. El motivo es obligatorio (máximo 500
/// caracteres); quién rechaza y cuándo los pone el servidor.
/// </summary>
public sealed record RechazarEnsamblePosCommand(int IdEnsamblePos, string? Motivo) : ICommand;
