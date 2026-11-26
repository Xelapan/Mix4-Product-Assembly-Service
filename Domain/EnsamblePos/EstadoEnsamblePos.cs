namespace mix4_product_assembly_service.Domain.EnsamblePos;

public enum EstadoEnsamblePos : byte
{
    Borrador = 0,
    Aplicado = 1,

    /// <summary>Completado por el operario cuando faltan existencias; bloqueado hasta que haya stock para aplicar.</summary>
    Completado = 3
}
