using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo.VistaPrevia;

/// <summary>Arma la vista previa a partir de dos cálculos ya hechos. Puro y determinista.</summary>
public static class ConstructorVistaPrevia
{
    /// <param name="ensamblePos">Cálculo de los renglones ya guardados.</param>
    /// <param name="total">Cálculo de ensamble POS + renglón en captura.</param>
    /// <param name="idsArticulosRenglon">Artículos que aporta el renglón en captura.</param>
    public static ResultadoVistaPrevia Construir(
        ResultadoCalculo ensamblePos, ResultadoCalculo total, IReadOnlyCollection<int> idsArticulosRenglon,
        IReadOnlyList<RenglonSolicitado>? renglones = null)
    {
        var acumulado = ConstruirAcumulado(ensamblePos, total);
        var porItem = ConstruirPorItem(total, idsArticulosRenglon);

        return new ResultadoVistaPrevia(
            acumulado,
            porItem,
            MontoEnsamblePos: ensamblePos.TotalMateriasPrimas,
            MontoRenglon: total.TotalMateriasPrimas - ensamblePos.TotalMateriasPrimas,
            MontoTotal: total.TotalMateriasPrimas,
            SumaPorItem: porItem.Aggregate(Monto.Cero, (suma, i) => suma + i.SumaInsumos),
            NumeroLineas: acumulado.Count,
            Faltantes: total.Faltantes,
            EsAplicable: total.EsAplicable,
            Motivos: total.Motivos,
            Renglones: ConstruirRenglones(renglones ?? [], porItem));
    }

    /// <summary>
    /// Costo y estado de cada renglón con los datos ya calculados de «Por ítem» del cálculo total, sin otra lectura.
    /// Cada artículo del renglón usa el costo unitario de su ítem y el costo se redondea una sola vez al final, por lo que
    /// la suma de renglones puede diferir de la de ítems en el redondeo de cada ítem (dentro de la tolerancia del cuadre).
    /// </summary>
    public static IReadOnlyList<FilaRenglon> ConstruirRenglones(
        IReadOnlyList<RenglonSolicitado> renglones, IReadOnlyList<FilaItem> porItem)
    {
        var itemPorArticulo = porItem.ToDictionary(i => i.IdArticulo);

        return renglones.Select(renglon =>
        {
            var platillo = itemPorArticulo[renglon.IdPlatillo];
            var opciones = renglon.Opciones
                .Select(o => (Opcion: o, Item: itemPorArticulo[o.IdArticulo]))
                .ToList();

            var costoUnitario = platillo.CostoUnitario.Valor + opciones.Sum(o => o.Item.CostoUnitario.Valor);

            return new FilaRenglon(
                renglon.IdRenglon,
                renglon.IdPlatillo,
                renglon.Cantidad,
                new Monto(renglon.Cantidad.Valor * costoUnitario),
                platillo.Estado,
                platillo.TieneFaltante || opciones.Any(o => o.Item.TieneFaltante),
                opciones
                    .Select(o => new FilaOpcionRenglon(o.Opcion.IdOpcionTipo, o.Opcion.IdArticulo, o.Item.Estado, o.Item.TieneFaltante))
                    .ToList());
        }).ToList();
    }

    /// <summary>
    /// Una fila por <see cref="ClaveMateriaPrima"/> del total. La existencia es la del artículo en la línea normal
    /// y null en la de gasto; el estado y la falta salen de <see cref="ResultadoCalculo.Faltantes"/> del total.
    /// </summary>
    private static List<FilaAcumulado> ConstruirAcumulado(ResultadoCalculo ensamblePos, ResultadoCalculo total)
    {
        var cantidadEnEnsamblePos = ensamblePos.MateriasPrimas.ToDictionary(m => m.Clave, m => m.Cantidad);
        var faltantes = total.Faltantes.ToDictionary(f => f.IdArticulo);

        return total.MateriasPrimas
            .Select(m =>
            {
                var enEnsamblePos = cantidadEnEnsamblePos.GetValueOrDefault(m.Clave);
                var faltante = faltantes.GetValueOrDefault(m.Clave.IdArticulo);
                return new FilaAcumulado(
                    m.Clave.IdArticulo,
                    m.Nombre,
                    m.Clave.Gasto,
                    EnEnsamblePos: enEnsamblePos,
                    EsteRenglon: m.Cantidad - enEnsamblePos,
                    Total: m.Cantidad,
                    Costo: m.Costo,
                    Monto: m.Monto,
                    Existencia: m.Clave.Gasto ? null : total.Existencias.GetValueOrDefault(m.Clave.IdArticulo),
                    Estado: faltante is null ? EstadoFila.Ok : EstadoFila.Faltante,
                    Falta: faltante?.Falta);
            })
            .OrderByDescending(f => f.Monto.Valor)
            .ThenBy(f => f.IdArticulo)
            .ThenBy(f => f.Gasto)
            .ToList();
    }

    private static List<FilaItem> ConstruirPorItem(ResultadoCalculo total, IReadOnlyCollection<int> idsArticulosRenglon)
    {
        var enFaltante = total.Faltantes.Select(f => f.IdArticulo).ToHashSet();

        return total.Items
            .Select(i =>
            {
                var insumos = i.Insumos
                    .Select(l => new FilaInsumo(
                        l.IdArticulo, l.Nombre, l.Gasto, l.Cantidad, l.Costo, l.Monto, enFaltante.Contains(l.IdArticulo)))
                    .ToList();

                return new FilaItem(
                    i.IdArticulo,
                    i.Nombre,
                    i.Cantidad,
                    i.Estado,
                    SoloIngreso: i.Estado == EstadoItem.SinFormula,
                    CostoUnitario: i.CostoUnitario,
                    SumaInsumos: i.SumaInsumos,
                    EsDelRenglon: idsArticulosRenglon.Contains(i.IdArticulo),
                    TieneFaltante: insumos.Any(l => l.ConFaltante),
                    Insumos: insumos);
            })
            .ToList();
    }
}
