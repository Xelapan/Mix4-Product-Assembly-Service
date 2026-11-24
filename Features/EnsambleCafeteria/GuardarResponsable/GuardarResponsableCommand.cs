using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.GuardarResponsable;

/// <summary>Guarda o quita el responsable de un borrador. Un código nulo, vacío o en blanco lo quita.</summary>
public sealed record GuardarResponsableCommand(int IdEnsamblePos, string? CodigoEmpleado) : ICommand;
