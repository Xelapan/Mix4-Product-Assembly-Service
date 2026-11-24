using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.VistaPrevia;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;

/// <summary>Respuesta de la vista previa. Cantidades y montos con 5 decimales; mapeo manual.</summary>
public sealed record VistaPreviaDto(
    IReadOnlyList<FilaAcumuladoDto> Acumulado,
    IReadOnlyList<FilaItemDto> PorItem,
    decimal MontoEnsamblePos,
    decimal MontoRenglon,
    decimal MontoTotal,
    decimal SumaPorItem,
    int NumeroLineas,
    IReadOnlyList<FaltanteDto> Faltantes,
    bool EsAplicable,
    IReadOnlyList<string> Motivos,
    IReadOnlyList<RenglonVistaPreviaDto> Renglones)
{
    public static VistaPreviaDto Desde(ResultadoVistaPrevia vista, IReadOnlyDictionary<int, string>? unidades = null) => new(
        Acumulado: vista.Acumulado.Select(f => FilaAcumuladoDto.Desde(f, unidades)).ToList(),
        PorItem: vista.PorItem.Select(f => FilaItemDto.Desde(f, unidades)).ToList(),
        MontoEnsamblePos: vista.MontoEnsamblePos.Valor,
        MontoRenglon: vista.MontoRenglon.Valor,
        MontoTotal: vista.MontoTotal.Valor,
        SumaPorItem: vista.SumaPorItem.Valor,
        NumeroLineas: vista.NumeroLineas,
        Faltantes: vista.Faltantes.Select(f => FaltanteDto.Desde(f, unidades)).ToList(),
        EsAplicable: vista.EsAplicable,
        Motivos: vista.Motivos.ToList(),
        Renglones: (vista.Renglones ?? []).Select(RenglonVistaPreviaDto.Desde).ToList());
}

public sealed record FilaAcumuladoDto(
    int IdArticulo,
    string Nombre,
    string Unidad,
    bool Gasto,
    decimal EnEnsamblePos,
    decimal EsteRenglon,
    decimal Total,
    decimal Costo,
    decimal Monto,
    decimal? Existencia,
    string Estado,
    decimal? Falta)
{
    public static FilaAcumuladoDto Desde(FilaAcumulado fila, IReadOnlyDictionary<int, string>? unidades = null) => new(
        fila.IdArticulo,
        fila.Nombre,
        unidades?.GetValueOrDefault(fila.IdArticulo) ?? string.Empty,
        fila.Gasto,
        fila.EnEnsamblePos.Valor,
        fila.EsteRenglon.Valor,
        fila.Total.Valor,
        fila.Costo.Valor,
        fila.Monto.Valor,
        fila.Existencia?.Valor,
        fila.Estado == EstadoFila.Faltante ? "faltante" : "ok",
        fila.Falta?.Valor);
}

public sealed record FilaItemDto(
    int IdArticulo,
    string Nombre,
    decimal Cantidad,
    string Estado,
    bool SoloIngreso,
    decimal CostoUnitario,
    decimal SumaInsumos,
    bool EsDelRenglon,
    bool TieneFaltante,
    IReadOnlyList<FilaInsumoDto> Insumos)
{
    public static FilaItemDto Desde(FilaItem fila, IReadOnlyDictionary<int, string>? unidades = null) => new(
        fila.IdArticulo, fila.Nombre, fila.Cantidad.Valor, fila.Estado.ToString(), fila.SoloIngreso,
        fila.CostoUnitario.Valor, fila.SumaInsumos.Valor, fila.EsDelRenglon, fila.TieneFaltante,
        fila.Insumos.Select(i => FilaInsumoDto.Desde(i, unidades)).ToList());
}

public sealed record FilaInsumoDto(
    int IdArticulo,
    string Nombre,
    string Unidad,
    bool Gasto,
    decimal Cantidad,
    decimal Costo,
    decimal Monto,
    bool ConFaltante)
{
    public static FilaInsumoDto Desde(FilaInsumo fila, IReadOnlyDictionary<int, string>? unidades = null) => new(
        fila.IdArticulo,
        fila.Nombre,
        unidades?.GetValueOrDefault(fila.IdArticulo) ?? string.Empty,
        fila.Gasto,
        fila.Cantidad.Valor,
        fila.Costo.Valor,
        fila.Monto.Valor,
        fila.ConFaltante);
}

public sealed record FaltanteDto(
    int IdArticulo,
    string Nombre,
    string Unidad,
    decimal Requerido,
    decimal Existencia,
    decimal Falta)
{
    public static FaltanteDto Desde(Faltante faltante, IReadOnlyDictionary<int, string>? unidades = null) => new(
        faltante.IdArticulo, faltante.Nombre, unidades?.GetValueOrDefault(faltante.IdArticulo) ?? string.Empty,
        faltante.Requerido.Valor, faltante.Existencia.Valor, faltante.Falta.Valor);
}

public sealed record RenglonVistaPreviaDto(
    int? IdRenglon,
    int IdPlatillo,
    decimal Cantidad,
    decimal Costo,
    string Estado,
    bool TieneFaltante,
    IReadOnlyList<OpcionRenglonVistaPreviaDto> Opciones)
{
    public static RenglonVistaPreviaDto Desde(FilaRenglon fila) => new(
        fila.IdRenglon, fila.IdPlatillo, fila.Cantidad.Valor, fila.Costo.Valor, fila.Estado.ToString(), fila.TieneFaltante,
        fila.Opciones.Select(o => new OpcionRenglonVistaPreviaDto(
            o.IdOpcionTipo, o.IdArticulo, o.Estado.ToString(), o.TieneFaltante)).ToList());
}

public sealed record OpcionRenglonVistaPreviaDto(
    string IdOpcionTipo,
    int IdArticulo,
    string Estado,
    bool TieneFaltante);
