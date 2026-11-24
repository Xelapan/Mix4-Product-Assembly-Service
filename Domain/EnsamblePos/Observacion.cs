using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

public sealed record Observacion
{
    public string? Texto { get; }

    public Observacion(string? texto)
    {
        Texto = texto;
    }

    public static Observacion Vacia => new((string?)null);

    public static Observacion De(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return Vacia;

        var recortado = texto.Trim();
        if (recortado.Length > 500)
            throw new ReglaNegocioException("Las observaciones no pueden superar los 500 caracteres.");

        return new Observacion(recortado);
    }
}
