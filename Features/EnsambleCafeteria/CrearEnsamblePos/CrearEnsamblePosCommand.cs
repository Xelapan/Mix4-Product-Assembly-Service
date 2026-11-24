using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CrearEnsamblePos;

/// <summary>El código de empleado es opcional: si llega, el borrador nace con ese responsable.</summary>
public sealed record CrearEnsamblePosCommand(int IdBodega, string? CodigoEmpleado = null) : ICommand<int>;
