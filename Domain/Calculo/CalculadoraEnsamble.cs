using System.Globalization;
using mix4_product_assembly_service.Domain.Comun;

namespace mix4_product_assembly_service.Domain.Calculo;

/// <summary>
/// Cálculo de ensamble puro (sin E/S): ítems, costo formulado, materias primas consolidadas y veredicto.
/// </summary>
public static class CalculadoraEnsamble
{
    public static ResultadoCalculo Calcular(int idBodega, EntradaCalculo entrada)
    {
        var ensamblados = Agrupar(entrada.Items).Select(i => Ensamblar(i, entrada)).ToList();
        var items = ensamblados.Select(e => e.Item).ToList();

        var materiasPrimas = Consolidar(items.Where(i => i.Estado == EstadoItem.ConFormula));

        var (faltantes, traslados) = CalcularFaltantesYTraslados(materiasPrimas, entrada);
        var conFaltante = faltantes.Select(f => f.IdArticulo).ToHashSet();
        materiasPrimas = materiasPrimas
            .Select(m => m with { ConFaltante = conFaltante.Contains(m.Clave.IdArticulo) })
            .ToList();

        var totalMateriasPrimas = Sumar(materiasPrimas.Select(m => m.Monto));
        var totalItems = Sumar(items.Select(i => i.Monto));

        var cuadre = Cuadre.Verificar(totalMateriasPrimas, items);

        var motivos = faltantes
            .Select(f => string.Create(CultureInfo.InvariantCulture, $"faltan {f.Falta.Valor:0.00000} {f.Nombre}"))
            .ToList();
        var hayErrorConfiguracion = items.Any(i => i.Estado == EstadoItem.ErrorConfiguracion);
        motivos.AddRange(ensamblados.SelectMany(e => e.Motivos));   // errores de configuración, en orden de ítems
        if (!cuadre.Cuadra)
            motivos.Add("el costo formulado no cuadra con las materias primas");

        return new ResultadoCalculo(idBodega, items, materiasPrimas, faltantes, cuadre,
            totalMateriasPrimas, totalItems,
            EsAplicable: faltantes.Count == 0 && cuadre.Cuadra && !hayErrorConfiguracion, Motivos: motivos,
            Existencias: entrada.Existencias,
            IdPanaderiaHermana: entrada.IdPanaderiaHermana,
            TrasladosRequeridos: traslados);
    }

    /// <summary>
    /// Por artículo (normal + gasto): requerido = Σ cantidades; existencia ausente = 0; faltante si
    /// requerido &gt; existencia. Si la cafetería tiene panadería hermana y el artículo está cubierto,
    /// el faltante se convierte en traslado sin generar advertencia. Orden: el de las materias primas.
    /// </summary>
    private static (List<Faltante> Faltantes, List<TrasladoMateriaPrima> Traslados) CalcularFaltantesYTraslados(
        IReadOnlyList<LineaMateriaPrima> materiasPrimas, EntradaCalculo entrada)
    {
        var faltantes = new List<Faltante>();
        var traslados = new List<TrasladoMateriaPrima>();
        var cubiertos = entrada.IdPanaderiaHermana is not null
            ? entrada.ArticulosCubiertosPorPanaderia
            : null;

        foreach (var g in materiasPrimas.GroupBy(m => m.Clave.IdArticulo))
        {
            var requerido = g.Aggregate(Cantidad.Cero, (s, m) => s + m.Cantidad);
            var existencia = entrada.Existencias.GetValueOrDefault(g.Key);
            if (!(requerido > existencia))
                continue;

            var primera = g.FirstOrDefault(m => !m.Clave.Gasto) ?? g.First();
            if (cubiertos is not null && cubiertos.Contains(g.Key))
            {
                var disponible = existencia.Valor > 0 ? existencia : Cantidad.Cero;
                traslados.Add(new TrasladoMateriaPrima(
                    g.Key, primera.Nombre, requerido - disponible, primera.Costo, primera.Precio));
            }
            else
            {
                faltantes.Add(new Faltante(g.Key, primera.Nombre, requerido, existencia, requerido - existencia));
            }
        }

        return (faltantes, traslados);
    }

    private static IEnumerable<ItemSolicitado> Agrupar(IEnumerable<ItemSolicitado> items) =>
        items.GroupBy(i => i.IdArticulo)
             .Select(g => new ItemSolicitado(g.Key, g.Aggregate(Cantidad.Cero, (s, i) => s + i.Cantidad)));

    /// <summary>
    /// Estado del ítem: más de una fórmula → error; insumo con cantidad y sin tipo → error;
    /// sin insumos tras filtros → sin fórmula; si no, con fórmula. Los motivos de error de
    /// configuración se devuelven junto al ítem.
    /// </summary>
    private static (ItemEnsamblado Item, IReadOnlyList<string> Motivos) Ensamblar(ItemSolicitado item, EntradaCalculo entrada)
    {
        if (!entrada.Catalogo.TryGetValue(item.IdArticulo, out var catalogo))
            throw new ReglaNegocioException($"El artículo {item.IdArticulo} no existe en el catálogo.");

        var formulacion = entrada.Formulaciones.GetValueOrDefault(item.IdArticulo) ?? FormulacionArticulo.SinFormula;

        if (formulacion.FormulasAutorizadas > 1)
            return (ItemConError(item, catalogo, formulacion),
                [$"el artículo {catalogo.Nombre} tiene {formulacion.FormulasAutorizadas} fórmulas autorizadas"]);

        var sinTipo = formulacion.Insumos
            .Where(i => i.Cantidad.Valor != 0 && i.ControlExistencias is null)
            .ToList();
        if (sinTipo.Count > 0)
            return (ItemConError(item, catalogo, formulacion),
                sinTipo.Select(i => $"el artículo {catalogo.Nombre} tiene el insumo {i.Nombre} sin tipo de artículo").ToList());

        // Se omiten líneas en 0 y sin control de existencias.
        var insumos = formulacion.Insumos
            .Where(i => i.Cantidad.Valor != 0 && i.ControlExistencias == true)
            .Select(i => new LineaInsumo(i.IdArticulo, i.Nombre, i.Gasto, i.Cantidad, i.Costo, i.Precio, Monto.De(i.Cantidad, i.Costo)))
            .ToList();

        if (insumos.Count == 0)   // sin fórmula → costo y precio de catálogo
            return (new ItemEnsamblado(item.IdArticulo, catalogo.Nombre, item.Cantidad, EstadoItem.SinFormula,
                formulacion.FormulasAutorizadas, catalogo.Costo, catalogo.Precio, Monto.Cero,
                Monto.De(item.Cantidad, catalogo.Costo), []), []);

        var suma = Sumar(insumos.Select(i => i.Monto));
        var costoUnitario = new Monto(suma.Valor / item.Cantidad.Valor);
        return (new ItemEnsamblado(item.IdArticulo, catalogo.Nombre, item.Cantidad, EstadoItem.ConFormula,
            formulacion.FormulasAutorizadas, costoUnitario, catalogo.Precio, suma,
            Monto.De(item.Cantidad, costoUnitario), insumos), []);
    }

    /// <summary>Ítem en error de configuración: sin insumos, costo 0, precio de catálogo (fuera de MP, cuadre y existencias).</summary>
    private static ItemEnsamblado ItemConError(ItemSolicitado item, ArticuloCatalogo catalogo, FormulacionArticulo formulacion) =>
        new(item.IdArticulo, catalogo.Nombre, item.Cantidad, EstadoItem.ErrorConfiguracion,
            formulacion.FormulasAutorizadas, Monto.Cero, catalogo.Precio, Monto.Cero, Monto.Cero, []);

    /// <summary>
    /// Una línea por (artículo, gasto) con la suma de cantidades ya redondeadas; costo y precio de la primera
    /// línea; ordenadas por monto descendente.
    /// </summary>
    private static List<LineaMateriaPrima> Consolidar(IEnumerable<ItemEnsamblado> itemsConFormula) =>
        itemsConFormula
            .SelectMany(i => i.Insumos)
            .GroupBy(l => new ClaveMateriaPrima(l.IdArticulo, l.Gasto))
            .Select(g =>
            {
                var primera = g.First();
                var cantidad = g.Aggregate(Cantidad.Cero, (s, l) => s + l.Cantidad);
                return new LineaMateriaPrima(g.Key, primera.Nombre, cantidad, primera.Costo, primera.Precio,
                    Monto.De(cantidad, primera.Costo), ConFaltante: false);
            })
            .OrderByDescending(m => m.Monto.Valor)
            .ThenBy(m => m.Clave.IdArticulo)
            .ThenBy(m => m.Clave.Gasto)
            .ToList();

    private static Monto Sumar(IEnumerable<Monto> montos) => montos.Aggregate(Monto.Cero, (s, m) => s + m);
}
