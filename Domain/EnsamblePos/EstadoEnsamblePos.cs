namespace mix4_product_assembly_service.Domain.EnsamblePos;

public enum EstadoEnsamblePos : byte
{
    Borrador = 0,
    Aplicado = 1,

    /// <summary>Enviado por la cafetería y a la espera de que el destino lo valide o lo rechace.</summary>
    EnRevision = 2
}
