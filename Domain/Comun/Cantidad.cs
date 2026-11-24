namespace mix4_product_assembly_service.Domain.Comun;

/// <summary>Cantidad con 5 decimales; se redondea al construirse.</summary>
public readonly record struct Cantidad
{
    public decimal Valor { get; }

    public Cantidad(decimal valor) => Valor = Redondeo.A5(valor);

    public static Cantidad Cero => new(0m);

    public static Cantidad operator +(Cantidad a, Cantidad b) => new(a.Valor + b.Valor);
    public static Cantidad operator -(Cantidad a, Cantidad b) => new(a.Valor - b.Valor);
    public static bool operator <(Cantidad a, Cantidad b) => a.Valor < b.Valor;
    public static bool operator >(Cantidad a, Cantidad b) => a.Valor > b.Valor;

    public override string ToString() => Valor.ToString("0.00000", System.Globalization.CultureInfo.InvariantCulture);
}
