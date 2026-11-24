using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo.VistaPrevia;

/// <summary>Vista previa de materias primas del ensamble POS más el renglón en captura. Solo lectura; nada se persiste.</summary>
public sealed record ResultadoVistaPrevia(
    IReadOnlyList<FilaAcumulado> Acumulado,
    IReadOnlyList<FilaItem> PorItem,
    Monto MontoEnsamblePos,
    Monto MontoRenglon,
    Monto MontoTotal,
    Monto SumaPorItem,
    int NumeroLineas,
    IReadOnlyList<Faltante> Faltantes,
    bool EsAplicable,
    IReadOnlyList<string> Motivos,
    IReadOnlyList<FilaRenglon>? Renglones = null);
