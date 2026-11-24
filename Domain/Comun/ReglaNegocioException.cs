namespace mix4_product_assembly_service.Domain.Comun;

public sealed class ReglaNegocioException : Exception
{
    public ReglaNegocioException(string message) : base(message)
    {
    }
}
