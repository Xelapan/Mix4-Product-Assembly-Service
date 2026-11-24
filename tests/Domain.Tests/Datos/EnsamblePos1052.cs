using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Datos;

/// <summary>
/// Datos de prueba reales del ensamble 1052 (Cafeteria Esperanza).
/// </summary>
internal static class EnsamblePos1052
{
    public const int Esperanza = 59;

    public const int Pollo = 15709, Chuleta = 25523, PorcionEnsalada = 6469, Arroz = 6540,
                     Limonada = 18182, PanConAjo = 6545, JugoPapaya = 6608, PanSinMantequilla = 27738,
                     EnsaladaMixta = 18817, PanConMantequilla = 27739;

    public const int Pechuga = 19690, Tocino = 460, ChuletaAhumada = 25461, EsenciaLimon = 18130,
                     Lechuga = 14492, PanQ050 = 6374, Tomate = 451, Aderezo = 1855, Relleno = 1852,
                     Cebolla = 620, Aceite = 635, Zanahoria = 2106, ArrozPrecocido = 412, SalsaVino = 407;

    /// <summary>Ítems como los arma la captura: plato + opciones × cantidad del renglón, sin agrupar.</summary>
    public static IReadOnlyList<ItemSolicitado> Items { get; } =
    [
        // Renglón 1 Pollo a la Plancha × 4: Porción ensalada mixta, Limonada cardamomo, Pan con ajo
        Item(Pollo, 4), Item(PorcionEnsalada, 4), Item(Limonada, 4), Item(PanConAjo, 4),
        // Renglón 2 Pollo a la Plancha × 2: Porción ensalada mixta, Jugo Papaya, Pan sin mantequilla
        Item(Pollo, 2), Item(PorcionEnsalada, 2), Item(JugoPapaya, 2), Item(PanSinMantequilla, 2),
        // Renglón 3 Chuleta × 2: Arroz, Ensalada mixta, Limonada cardamomo, Pan con ajo, Pan con mantequilla
        Item(Chuleta, 2), Item(Arroz, 2), Item(EnsaladaMixta, 2), Item(Limonada, 2), Item(PanConAjo, 2),
        Item(PanConMantequilla, 2),
    ];

    const decimal CPechuga = 24.35200m, CTocino = 32.14370m, CChuletaAhumada = 26.78551m, CEsencia = 6.44639m,
                  CLechuga = 20.53673m, CPan = 0.20328m, CTomate = 6.31582m, CAderezo = 5.37422m,
                  CRelleno = 28.51743m, CCebolla = 10.52694m, CAceite = 44.46531m, CZanahoria = 5.78961m,
                  CArroz = 4.80389m, CSalsaVino = 2.79631m;

    // Precios de catálogo de materias primas: solo estas cuatro tienen precio.
    const decimal PTocino = 19.00000m, PPan = 0.50000m, PCebolla = 3.50000m, PArroz = 5.00000m;

    /// <summary>
    /// Salida de Pro_ObtenerFormulacion por ítem para la cantidad total.
    /// Derivado de la receta × múltiplo (onza→libra 0.06250, onza→galón 0.01244).
    /// </summary>
    public static IReadOnlyDictionary<int, FormulacionArticulo> Formulaciones { get; } = new Dictionary<int, FormulacionArticulo>
    {
        [Pollo] = Formula(   // × 6
            Insumo(Pechuga, "pechuga pollo bandeja", 1.21860m, CPechuga),
            Insumo(Tocino, "tocino perry", 0.37500m, CTocino, precio: PTocino),
            Insumo(Lechuga, "pr lechuga escarola", 0.30000m, CLechuga),
            Insumo(Aderezo, "pr aderezo mil islas", 0.24000m, CAderezo),
            Insumo(Tomate, "tomate rojo", 0.26250m, CTomate),
            Insumo(Zanahoria, "zanahoria", 0.07500m, CZanahoria),
            Insumo(Cebolla, "cebolla", 0.06000m, CCebolla, precio: PCebolla),
            Insumo(Aceite, "aceite girasol", 0.01866m, CAceite),
            Insumo(PanQ050, "Pan Q0.50", 12.00000m, CPan, precio: PPan),
            Insumo(80001, "agua", 0.50000m, 0.01000m, control: false)),
        [Chuleta] = Formula(   // × 2
            Insumo(ChuletaAhumada, "chuleta ahumada", 0.43750m, CChuletaAhumada),
            Insumo(SalsaVino, "pr salsa vino", 0.31250m, CSalsaVino),
            Insumo(Relleno, "pr relleno champinon", 0.06250m, CRelleno),
            Insumo(Lechuga, "pr lechuga escarola", 0.10000m, CLechuga),
            Insumo(Aderezo, "pr aderezo mil islas", 0.08000m, CAderezo),
            Insumo(Tomate, "tomate rojo", 0.08750m, CTomate),
            Insumo(Zanahoria, "zanahoria", 0.02500m, CZanahoria),
            Insumo(Cebolla, "cebolla", 0.02000m, CCebolla, precio: PCebolla),
            Insumo(Aceite, "aceite girasol", 0.004976m, CAceite),        // ensamble 1052: 0.004976 → 0.00498
            Insumo(1578, "01BATCH", 4.00000m, 0.00000m, control: false)), // dato real del SP (MIXJulio)
        [PorcionEnsalada] = Formula(   // × 6
            Insumo(Tomate, "tomate rojo", 0.26250m, CTomate),
            Insumo(Zanahoria, "zanahoria", 0.07500m, CZanahoria),
            Insumo(Cebolla, "cebolla", 0.06000m, CCebolla, precio: PCebolla),
            Insumo(Lechuga, "pr lechuga escarola", 0.01875m, CLechuga),
            Insumo(Aderezo, "pr aderezo mil islas", 0.016425m, CAderezo)),
        [Arroz] = Formula(Insumo(ArrozPrecocido, "arroz precocido gallo dorado", 0.18420m, CArroz, precio: PArroz)),   // × 2
        [Limonada] = Formula(Insumo(EsenciaLimon, "pr esencia limon cardamomo", 1.64250m, CEsencia)),  // × 6
        [PanConAjo] = Formula(Insumo(PanQ050, "Pan Q0.50", 12.00000m, CPan, precio: PPan)),                         // × 6
        [JugoPapaya] = FormulacionArticulo.SinFormula,
        [PanSinMantequilla] = FormulacionArticulo.SinFormula,
        [EnsaladaMixta] = FormulacionArticulo.SinFormula,
        [PanConMantequilla] = FormulacionArticulo.SinFormula,
    };

    /// <summary>
    /// Catálogo: costo 0.00000 en los 10. Precios del ensamble: Pollo y Chuleta
    /// 39.00000, Porción ensalada mixta 13.00000, Arroz 5.00000, Pan con ajo y los 4 sin fórmula 0.00000.
    /// </summary>
    public static IReadOnlyDictionary<int, ArticuloCatalogo> Catalogo { get; } = new[]
    {
        Articulo(Pollo, "Pollo a la Plancha", precio: 39.00000m),
        Articulo(Chuleta, "Chuleta Cerdo Salsa Champinon.", precio: 39.00000m),
        Articulo(PorcionEnsalada, "Porcion ensalada mixta", precio: 13.00000m),
        Articulo(Arroz, "Arroz", precio: 5.00000m),
        Articulo(Limonada, "Limonada cardamomo", precio: 3.00000m),
        Articulo(PanConAjo, "Pan con ajo"),
        Articulo(JugoPapaya, "Jugo Papaya"),
        Articulo(PanSinMantequilla, "Pan sin mantequilla"),
        Articulo(EnsaladaMixta, "Ensalada mixta"),
        Articulo(PanConMantequilla, "Pan con mantequilla"),
    }.ToDictionary(a => a.IdArticulo);

    /// <summary>Existencias reales de Cafeteria Esperanza (Id 59).</summary>
    public static IReadOnlyDictionary<int, Cantidad> ExistenciasEsperanza { get; } = Existencias(
        (Pechuga, 2.90000m), (Tocino, 4.00000m), (ChuletaAhumada, 1.65625m), (EsenciaLimon, 7.51625m),
        (Lechuga, 7.50000m), (PanQ050, 50.00000m), (Tomate, 4.29080m), (Aderezo, 5.73324m),
        (Relleno, 0.46875m), (Cebolla, 10.73467m), (Aceite, 3.00000m), (Zanahoria, 3.40788m),
        (ArrozPrecocido, 27.19937m), (SalsaVino, 11.96875m));

    public static EntradaCalculo Entrada(IReadOnlyDictionary<int, Cantidad> existencias) =>
        new(Items, Formulaciones, Catalogo, existencias);
}
