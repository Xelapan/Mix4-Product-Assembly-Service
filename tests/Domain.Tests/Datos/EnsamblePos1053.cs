using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Datos;

/// <summary>
/// Datos de prueba del ensamble 1053 (borrador, Cafeteria Esperanza) para las vistas «Por ítem» y «Acumulado».
/// Los Ids ≥ 80000 son sintéticos donde el ensamble no da Id; las cifras son del ensamble.
/// </summary>
internal static class EnsamblePos1053
{
    public const int Tipico = 6528, LosAltos = 17672, CordonBleu = 6508, Arroz = 6540, Limonada = 18182,
                     PanSinMantequilla = 27738;
    public const int JamonPavo = 80301, FrijolVolteado = 80302, Champurrada = 80303, CafeTermo = 80304,
                     Chorizo = 80305, FrijolParado = 80306, PlatanoFrito = 80307, HuevosRevueltos = 80308,
                     Macedonia = 80309;

    public const int Aceite = 635, Cebolla = 620, PanQ050 = 6374, EsenciaLimon = 18130, ArrozPrecocido = 412,
                     Tomate = 451;
    public const int PrCordonBlue = 80401, Chuchito = 80402, Huevo = 80403, SalsaTomate = 80404, Queso = 80405,
                     JamonPavoAlemana = 80406, PrFrijolVolteado = 80407, Cafe = 80408, Crema = 80409,
                     Sandia = 80410, ChorizoAlemana = 80411, FrijolColorado = 80412, Chile = 80413,
                     Cilantro = 80414, Platano = 80415, PrMacedonia = 80416, Ajo = 80417, SandiaDecoracion = 80418;

    const decimal CAceite = 44.46531m, CCebolla = 10.52694m, CPan = 0.20328m, CHuevo = 0.95486m,
                  CSalsaTomate = 6.89083m, CSandia = 18.94743m;

    public static IReadOnlyList<ItemSolicitado> Items { get; } =
    [
        // Renglón 1 Tipico × 3: Jamon de pavo, Frijol volteado, Champurrada, Cafe Termo
        Item(Tipico, 3), Item(JamonPavo, 3), Item(FrijolVolteado, 3), Item(Champurrada, 3), Item(CafeTermo, 3),
        // Renglón 2 Los altos × 2: Chorizo, Frijol parado, Platano frito, Huevos revueltos (sf), Cafe Termo
        Item(LosAltos, 2), Item(Chorizo, 2), Item(FrijolParado, 2), Item(PlatanoFrito, 2), Item(HuevosRevueltos, 2),
        Item(CafeTermo, 2),
        // Renglón 3 Cordon Bleu × 2: Arroz, Macedonia, Limonada cardamomo, Pan sin mantequilla (sf)
        Item(CordonBleu, 2), Item(Arroz, 2), Item(Macedonia, 2), Item(Limonada, 2), Item(PanSinMantequilla, 2),
    ];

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
        Articulo(Tipico, "Tipico", precio: 42.00000m), Articulo(LosAltos, "Los altos", precio: 55.00000m),
        Articulo(CordonBleu, "Cordon Bleu", precio: 55.00000m), Articulo(Arroz, "Arroz"),
        Articulo(Limonada, "Limonada cardamomo"), Articulo(PanSinMantequilla, "Pan sin mantequilla"),
        Articulo(JamonPavo, "Jamon de pavo"), Articulo(FrijolVolteado, "Frijol volteado"),
        Articulo(Champurrada, "Champurrada"), Articulo(CafeTermo, "Cafe Termo"), Articulo(Chorizo, "Chorizo"),
        Articulo(FrijolParado, "Frijol parado"), Articulo(PlatanoFrito, "Platano frito"),
        Articulo(HuevosRevueltos, "Huevos revueltos"), Articulo(Macedonia, "Macedonia"),
    }.ToDictionary(a => a.IdArticulo);

    /// <summary>Existencias de Cafeteria Esperanza de la vista «Acumulado».</summary>
    public static IReadOnlyDictionary<int, Cantidad> ExistenciasEsperanza { get; } = Existencias(
        (PrCordonBlue, 21.00000m), (Chuchito, 66.00000m), (Huevo, 924.00000m), (ChorizoAlemana, 4.00000m),
        (Cafe, 16.34000m), (FrijolColorado, -3.25025m), (EsenciaLimon, 7.51625m), (PrMacedonia, 8.43750m),
        (SalsaTomate, 13.09375m), (Crema, 7.60000m), (PanQ050, 50.00000m), (PrFrijolVolteado, 41.50000m),
        (Aceite, 5.00000m), (Platano, 323.00000m), (JamonPavoAlemana, 4.00000m), (ArrozPrecocido, 27.19937m),
        (Cebolla, 10.73467m), (Sandia, 22.90452m), (Queso, 1.76187m), (Tomate, 4.29080m), (Chile, 1.46980m),
        (Cilantro, 68.71740m));

    public static EntradaCalculo Entrada() => new(Items, Formulaciones, Catalogo, ExistenciasEsperanza);
}
