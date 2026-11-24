namespace mix4_product_assembly_service.Domain.Comun;

/// <summary>Costo, precio, monto o total con 5 decimales; se redondea al construirse.</summary>
public readonly record struct Monto
{
    public decimal Valor { get; }

    public Monto(decimal valor) => Valor = Redondeo.A5(valor);

    public static Monto Cero => new(0m);

    /// <summary>A5(cantidad × costo).</summary>
    public static Monto De(Cantidad cantidad, Monto costo) => new(cantidad.Valor * costo.Valor);

    public static Monto operator +(Monto a, Monto b) => new(a.Valor + b.Valor);
    public static Monto operator -(Monto a, Monto b) => new(a.Valor - b.Valor);

    public override string ToString() => Valor.ToString("0.00000", System.Globalization.CultureInfo.InvariantCulture);
}
