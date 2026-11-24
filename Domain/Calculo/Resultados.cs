using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo;

public enum EstadoItem
{
    ConFormula,
    SinFormula,
    ErrorConfiguracion
}

/// <summary>Insumo de un ítem con fórmula. Monto = A5(cantidad × costo).</summary>
public sealed record LineaInsumo(int IdArticulo, string Nombre, bool Gasto, Cantidad Cantidad, Monto Costo, Monto Precio, Monto Monto);

/// <summary>Ítem ensamblado: precio siempre de catálogo; costo formulado o de catálogo según el estado.</summary>
public sealed record ItemEnsamblado(
    int IdArticulo,
    string Nombre,
    Cantidad Cantidad,
    EstadoItem Estado,
    int FormulasAutorizadas,
    Monto CostoUnitario,
    Monto Precio,
    Monto SumaInsumos,
    Monto Monto,
    IReadOnlyList<LineaInsumo> Insumos);

public readonly record struct ClaveMateriaPrima(int IdArticulo, bool Gasto);

/// <summary>Materia prima consolidada por (artículo, gasto).</summary>
public sealed record LineaMateriaPrima(
    ClaveMateriaPrima Clave,
    string Nombre,
    Cantidad Cantidad,
    Monto Costo,
    Monto Precio,
    Monto Monto,
    bool ConFaltante);

/// <summary>Faltante por artículo (normal + gasto). Falta = A5(Requerido − Existencia).</summary>
public sealed record Faltante(int IdArticulo, string Nombre, Cantidad Requerido, Cantidad Existencia, Cantidad Falta);

/// <summary>Cuadre entre materias primas e ítems con fórmula.</summary>
public sealed record Cuadre(
    Monto TotalMateriasPrimas,
    Monto TotalFormulado,
    Monto Diferencia,
    Monto Tolerancia,
    int NumeroItemsFormulados,
    bool Cuadra)
{
    /// <summary>Tolerancia por ítem con fórmula: un cienmilésimo.</summary>
    private const decimal ToleranciaPorItem = 0.00001m;

    /// <summary>
    /// Solo cuentan los ítems <see cref="EstadoItem.ConFormula"/>. Diferencia = A5(|MP − Formulado|);
    /// Tolerancia = 0.00001 × N; Cuadra = Diferencia ≤ Tolerancia.
    /// </summary>
    public static Cuadre Verificar(Monto totalMateriasPrimas, IEnumerable<ItemEnsamblado> items)
    {
        var formulados = items.Where(i => i.Estado == EstadoItem.ConFormula).ToList();
        var totalFormulado = formulados.Aggregate(Monto.Cero, (suma, i) => suma + i.Monto);
        var diferencia = new Monto(Math.Abs(totalMateriasPrimas.Valor - totalFormulado.Valor));
        var tolerancia = new Monto(ToleranciaPorItem * formulados.Count);

        return new Cuadre(totalMateriasPrimas, totalFormulado, diferencia, tolerancia, formulados.Count,
            Cuadra: diferencia.Valor <= tolerancia.Valor);
    }
}

public sealed record ResultadoCalculo(
    int IdBodega,
    IReadOnlyList<ItemEnsamblado> Items,
    IReadOnlyList<LineaMateriaPrima> MateriasPrimas,
    IReadOnlyList<Faltante> Faltantes,
    Cuadre? Cuadre,
    Monto TotalMateriasPrimas,
    Monto TotalItems,
    bool EsAplicable,
    IReadOnlyList<string> Motivos,
    IReadOnlyDictionary<int, Cantidad> Existencias)
{
    /// <summary>Lo único que impide aplicar son faltantes de existencia: sin errores de configuración y con el costo cuadrado.</summary>
    public bool EsAplicableSinExistencia =>
        (Cuadre is null || Cuadre.Cuadra) && Items.All(i => i.Estado != EstadoItem.ErrorConfiguracion);

    /// <summary>Los motivos que no son faltantes: la calculadora los agrega después de los de existencia.</summary>
    public IReadOnlyList<string> MotivosSinExistencia => Motivos.Skip(Faltantes.Count).ToList();
}
