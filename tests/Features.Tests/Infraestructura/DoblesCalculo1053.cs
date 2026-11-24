using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Puertos;

namespace Features.Tests.Infraestructura;

/// <summary>
/// Datos del ensamble 1053 (borrador, Cafeteria Esperanza, bodega 59) para las vistas «Por ítem» y «Acumulado».
/// Copia de <c>tests/Domain.Tests/Datos/EnsamblePos1053.cs</c> (ese tipo es <c>internal</c> de otro ensamblado de
/// pruebas): las cifras son las mismas; cambian los ids de los ítems, que aquí son los reales de MIXJulio.
/// Los ids ≥ 80000 son sintéticos donde el ensamble no da id; los precios y costos de
/// catálogo que el ensamble no publica son complemento sintético en 0.00000.
/// </summary>
internal static class Datos1053
{
    // Ítems (ids reales de MIXJulio)
    public const int Tipico = 6528, LosAltos = 17672, CordonBleu = 6508, JamonPavo = 20093, FrijolVolteado = 6537,
                     FrijolParado = 6538, Champurrada = 17925, CafeTermo = 6570, Chorizo = 15405,
                     PlatanoFrito = 16164, HuevosRevueltos = 6514, Macedonia = 6541, Arroz = 6540,
                     Limonada = 18182, PanSinMantequilla = 27738;

    // Materias primas con id en el ensamble
    public const int Aceite = 635, Cebolla = 620, PanQ050 = 6374, EsenciaLimon = 18130, ArrozPrecocido = 412,
                     Tomate = 451;

    // Materias primas sin id en el ensamble
    public const int PrCordonBlue = 80401, Chuchito = 80402, Huevo = 80403, SalsaTomate = 80404, Queso = 80405,
                     JamonPavoAlemana = 80406, PrFrijolVolteado = 80407, Cafe = 80408, Crema = 80409,
                     Sandia = 80410, ChorizoAlemana = 80411, FrijolColorado = 80412, Chile = 80413,
                     Cilantro = 80414, Platano = 80415, PrMacedonia = 80416, Ajo = 80417, SandiaDecoracion = 80418;

    // Tipos de opción (sintéticos; el ensamble da el nombre del tipo pero no su id)
    public const string TipoEmbutido = "EMBUTIDO", TipoFrijol = "OPCION_FRIJOL", TipoPan14 = "PAN_14",
                        TipoBebidaCaliente = "BEBIDA_CALIENTE", TipoPlatano = "OPCION_PLATANO",
                        TipoHuevo = "OPCION_HUEVO", TipoGuarnicion1 = "GUARNICION_1",
                        TipoGuarnicion2 = "GUARNICION_2", TipoBebida = "BEBIDA", TipoPan16 = "PAN_16";

    const decimal CAceite = 44.46531m, CCebolla = 10.52694m, CPan = 0.20328m, CHuevo = 0.95486m,
                  CSalsaTomate = 6.89083m, CSandia = 18.94743m;

    /// <summary>Cantidad total de cada ítem a la que corresponde la fórmula de <see cref="Formulaciones"/>.</summary>
    public static IReadOnlyDictionary<int, decimal> CantidadReferencia { get; } = new Dictionary<int, decimal>
    {
        [Tipico] = 3, [JamonPavo] = 3, [FrijolVolteado] = 3, [Champurrada] = 3, [CafeTermo] = 5,
        [LosAltos] = 2, [Chorizo] = 2, [FrijolParado] = 2, [PlatanoFrito] = 2, [HuevosRevueltos] = 2,
        [CordonBleu] = 2, [Arroz] = 2, [Macedonia] = 2, [Limonada] = 2, [PanSinMantequilla] = 2,
    };

    /// <summary>Insumos de cada ítem para su cantidad de referencia (la que entrega Pro_ObtenerFormulacion).</summary>
    public static IReadOnlyDictionary<int, FormulacionArticulo> Formulaciones { get; } = new Dictionary<int, FormulacionArticulo>
    {
        [CordonBleu] = Formula(
            Insumo(PrCordonBlue, "pr cordon blue", 2.00000m, 10.97377m),
            Insumo(PanQ050, "Pan Q0.50", 5.00000m, CPan),
            Insumo(Aceite, "aceite girasol", 0.01244m, CAceite)),
        [Macedonia] = Formula(Insumo(PrMacedonia, "pr macedonia vegetales", 0.37500m, 7.68536m)),
        [Limonada] = Formula(Insumo(EsenciaLimon, "pr esencia limon cardamomo", 0.54750m, 6.44639m)),
        [Arroz] = Formula(Insumo(ArrozPrecocido, "arroz precocido gallo dorado", 0.18420m, 4.80389m)),
        [PanSinMantequilla] = FormulacionArticulo.SinFormula,
        [Tipico] = Formula(
            Insumo(Chuchito, "pr chuchito salsa roja", 3.00000m, 4.10606m),
            Insumo(Huevo, "huevo cafeteria granja azul", 6.00000m, CHuevo),
            Insumo(SalsaTomate, "pr salsa tomate", 0.28125m, CSalsaTomate),
            Insumo(Queso, "queso seco zacapa", 0.00938m, 26.78385m),
            Insumo(Cebolla, "cebolla", 0.02250m, CCebolla),
            Insumo(Aceite, "aceite girasol", 0.00373m, CAceite)),
        [JamonPavo] = Formula(Insumo(JamonPavoAlemana, "jamon pavo alemana", 0.05625m, 21.42838m)),
        [FrijolVolteado] = Formula(
            Insumo(PrFrijolVolteado, "pr frijol volteado", 0.37500m, 4.24238m),
            Insumo(Cebolla, "cebolla", 0.00750m, CCebolla),
            Insumo(Aceite, "aceite girasol", 0.00112m, CAceite)),
        [Champurrada] = Formula(Insumo(PanQ050, "Pan Q0.50", 3.00000m, CPan)),
        [CafeTermo] = Formula(Insumo(Cafe, "cafe tostado mezcla", 0.22050m, 38.12309m)),   // cantidad total 5
        [LosAltos] = Formula(
            Insumo(Huevo, "huevo cafeteria granja azul", 4.00000m, CHuevo),
            Insumo(Crema, "crema trebolac", 0.05552m, 32.00056m),
            Insumo(SalsaTomate, "pr salsa tomate", 0.12500m, CSalsaTomate),
            Insumo(Sandia, "sandia", 0.01657m, CSandia),
            Insumo(Sandia, "sandia (Gasto)", 0.01657m, CSandia, gasto: true),
            Insumo(Aceite, "aceite girasol", 0.00249m, CAceite),
            // Líneas en 0.00000 que el SP devuelve (ensamble). Pan Q0.50 es de Los altos según el ensamble;
            // asignación sintética de ajo y pr sandia decoracion a Los altos (el ensamble no dice a qué ítem van).
            Insumo(PanQ050, "Pan Q0.50", 0.00000m, CPan),
            Insumo(Ajo, "ajo", 0.00000m, 1.00000m),
            Insumo(SandiaDecoracion, "pr sandia decoracion", 0.00000m, 1.00000m)),
        [Chorizo] = Formula(Insumo(ChorizoAlemana, "chorizo alemana", 0.25000m, 33.92809m)),
        [FrijolParado] = Formula(
            Insumo(FrijolColorado, "frijol colorado", 0.37500m, 14.73720m),
            Insumo(Tomate, "tomate rojo", 0.03750m, 6.31582m),
            Insumo(Cebolla, "cebolla", 0.01875m, CCebolla),
            Insumo(Chile, "chile pimiento rojo", 0.01875m, 8.42171m),
            Insumo(Cilantro, "cilantro", 0.12000m, 0.52625m)),
        [PlatanoFrito] = Formula(
            Insumo(Platano, "platano unidad", 1.00000m, 1.39733m),
            Insumo(Aceite, "aceite girasol", 0.01244m, CAceite)),
        [HuevosRevueltos] = FormulacionArticulo.SinFormula,
    };

    /// <summary>
    /// Precios de Tipico 42.00000, Los altos y Cordon Bleu 55.00000 (ensamble); costo 0.00000 de los sin fórmula.
    /// </summary>
    public static IReadOnlyDictionary<int, ArticuloCatalogo> Catalogo { get; } = new[]
    {
        Articulo(Tipico, "Tipico", 42.00000m), Articulo(LosAltos, "Los altos", 55.00000m),
        Articulo(CordonBleu, "Cordon Bleu", 55.00000m), Articulo(Arroz, "Arroz"),
        Articulo(Limonada, "Limonada cardamomo"), Articulo(PanSinMantequilla, "Pan sin mantequilla"),
        Articulo(JamonPavo, "Jamon de pavo"), Articulo(FrijolVolteado, "Frijol volteado"),
        Articulo(Champurrada, "Champurrada"), Articulo(CafeTermo, "Cafe Termo"), Articulo(Chorizo, "Chorizo"),
        Articulo(FrijolParado, "Frijol parado"), Articulo(PlatanoFrito, "Platano frito"),
        Articulo(HuevosRevueltos, "Huevos revueltos"), Articulo(Macedonia, "Macedonia"),
    }.ToDictionary(a => a.IdArticulo);

    /// <summary>Existencias de Cafeteria Esperanza de la vista «Acumulado».</summary>
    public static IReadOnlyDictionary<int, Cantidad> ExistenciasEsperanza { get; } = new (int Id, decimal Cantidad)[]
    {
        (PrCordonBlue, 21.00000m), (Chuchito, 66.00000m), (Huevo, 924.00000m), (ChorizoAlemana, 4.00000m),
        (Cafe, 16.34000m), (FrijolColorado, -3.25025m), (EsenciaLimon, 7.51625m), (PrMacedonia, 8.43750m),
        (SalsaTomate, 13.09375m), (Crema, 7.60000m), (PanQ050, 50.00000m), (PrFrijolVolteado, 41.50000m),
        (Aceite, 5.00000m), (Platano, 323.00000m), (JamonPavoAlemana, 4.00000m), (ArrozPrecocido, 27.19937m),
        (Cebolla, 10.73467m), (Sandia, 22.90452m), (Queso, 1.76187m), (Tomate, 4.29080m), (Chile, 1.46980m),
        (Cilantro, 68.71740m),
    }.ToDictionary(f => f.Id, f => new Cantidad(f.Cantidad));

    /// <summary>
    /// Opciones configuradas de los tres platillos: las que eligió el cajero en el ensamble más alguna alternativa
    /// real del tipo. Los ids de tipo son sintéticos.
    /// </summary>
    public static IReadOnlyDictionary<int, ConfiguracionPlatillo> Configuraciones { get; } = new[]
    {
        Configuracion(Tipico,
            (TipoEmbutido, [JamonPavo]), (TipoFrijol, [FrijolParado, FrijolVolteado]),
            (TipoPan14, [Champurrada]), (TipoBebidaCaliente, [CafeTermo])),
        Configuracion(LosAltos,
            (TipoEmbutido, [Chorizo]), (TipoFrijol, [FrijolParado, FrijolVolteado]),
            (TipoPlatano, [PlatanoFrito]), (TipoHuevo, [HuevosRevueltos]), (TipoBebidaCaliente, [CafeTermo])),
        Configuracion(CordonBleu,
            (TipoGuarnicion1, [Arroz, Macedonia, 6469]), (TipoGuarnicion2, [Arroz, Macedonia, 6469]),
            (TipoBebida, [Limonada]), (TipoPan16, [PanSinMantequilla, 27739])),
    }.ToDictionary(c => c.IdPlatillo);

    static Insumo Insumo(int id, string nombre, decimal cantidadCruda, decimal costo, bool gasto = false) =>
        new(id, nombre, new Cantidad(cantidadCruda), new Monto(costo), new Monto(0m), gasto, true);

    static FormulacionArticulo Formula(params Insumo[] insumos) => new(1, insumos);

    static ArticuloCatalogo Articulo(int id, string nombre, decimal precio = 0m) =>
        new(id, nombre, new Monto(0m), new Monto(precio));

    static ConfiguracionPlatillo Configuracion(int idPlatillo, params (string Tipo, int[] Articulos)[] tipos) =>
        new(idPlatillo, true, tipos.ToDictionary(
            t => t.Tipo, t => (IReadOnlySet<int>)t.Articulos.ToHashSet(), StringComparer.OrdinalIgnoreCase));
}

/// <summary>Fórmulas del 1053 en memoria; escala los insumos por la cantidad pedida respecto a la de referencia.</summary>
internal sealed class FormulacionesDoble : IFormulaciones
{
    public Task<FormulacionArticulo> ObtenerAsync(int idArticulo, Cantidad cantidadTotal, CancellationToken ct)
    {
        if (!Datos1053.Formulaciones.TryGetValue(idArticulo, out var formulacion) || formulacion.FormulasAutorizadas == 0)
            return Task.FromResult(FormulacionArticulo.SinFormula);

        var referencia = Datos1053.CantidadReferencia[idArticulo];
        if (cantidadTotal.Valor == referencia)
            return Task.FromResult(formulacion);

        var factor = cantidadTotal.Valor / referencia;
        var escalados = formulacion.Insumos
            .Select(i => i with { Cantidad = new Cantidad(i.Cantidad.Valor * factor) })
            .ToList();
        return Task.FromResult(formulacion with { Insumos = escalados });
    }

    public async Task<IReadOnlyList<FormulacionArticulo>> ObtenerVariasAsync(IReadOnlyList<ItemSolicitado> items, CancellationToken ct)
    {
        var resultado = new List<FormulacionArticulo>(items.Count);
        foreach (var item in items)
            resultado.Add(await ObtenerAsync(item.IdArticulo, item.Cantidad, ct));
        return resultado;
    }
}

internal sealed class CatalogoArticulosDoble : ICatalogoArticulos
{
    public Task<IReadOnlyDictionary<int, ArticuloCatalogo>> ObtenerAsync(
        IReadOnlyCollection<int> idsArticulo, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<int, ArticuloCatalogo>>(
            idsArticulo.Where(Datos1053.Catalogo.ContainsKey).Distinct().ToDictionary(id => id, id => Datos1053.Catalogo[id]));
}

/// <summary>Existencias de la bodega 59; sin fila = no aparece (= 0), como el adaptador real.</summary>
internal sealed class ExistenciasDoble : IExistencias
{
    public Task<IReadOnlyDictionary<int, Cantidad>> ObtenerAsync(
        int idBodega, IReadOnlyCollection<int> idsArticulo, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<int, Cantidad>>(
            idsArticulo.Where(Datos1053.ExistenciasEsperanza.ContainsKey).Distinct()
                .ToDictionary(id => id, id => Datos1053.ExistenciasEsperanza[id]));
}

/// <summary>Configuración de Tipico, Los altos y Cordon Bleu; cualquier otro platillo no es plato fuerte.</summary>
internal sealed class ConfiguracionOpcionesDoble : IConfiguracionOpciones
{
    public Task<ConfiguracionPlatillo> ObtenerAsync(int idPlatillo, CancellationToken ct = default) =>
        Task.FromResult(Datos1053.Configuraciones.TryGetValue(idPlatillo, out var config)
            ? config
            : new ConfiguracionPlatillo(idPlatillo, false, new Dictionary<string, IReadOnlySet<int>>()));
}
