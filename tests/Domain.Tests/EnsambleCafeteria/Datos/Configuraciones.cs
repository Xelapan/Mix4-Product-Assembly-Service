using mix4_product_assembly_service.Domain.EnsamblePos;

namespace Domain.Tests.EnsambleCafeteria.Datos;

public static class Configuraciones
{
    public static ConfiguracionPlatillo PolloALaPlancha => new(
        IdPlatillo: 15709,
        TieneFormulaAutorizada: true,
        OpcionesPorTipo: new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["GUARNICION_1"] = new HashSet<int> { 6469 },
            ["BEBIDA"] = new HashSet<int> { 6584, 6608, 9248, 18182, 15393, 27949 },
            ["PAN_16"] = new HashSet<int> { 6545, 27739, 27738 }
        });

    public static ConfiguracionPlatillo ChuletaCerdo => new(
        IdPlatillo: 25523,
        TieneFormulaAutorizada: true,
        OpcionesPorTipo: new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["GUARNICION_1"] = new HashSet<int> { 6540 },
            ["GUARNICION_2"] = new HashSet<int> { 18817 },
            ["BEBIDA_FRIA"] = new HashSet<int> { 6584, 9248, 18182, 15393, 27949 },
            ["PAN_14"] = new HashSet<int> { 6545, 27739, 27738 },
            ["PAN_16"] = new HashSet<int> { 27739, 27738 }
        });

    public static ConfiguracionPlatillo CordonBleu => new(
        IdPlatillo: 6508,
        TieneFormulaAutorizada: true,
        OpcionesPorTipo: new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["GUARNICION_1"] = new HashSet<int> { 6540, 6541, 6469 },
            ["GUARNICION_2"] = new HashSet<int> { 6540, 6541, 6469 },
            ["BEBIDA"] = new HashSet<int> { 6584, 18182, 15393, 27949 },
            ["PAN_16"] = new HashSet<int> { 27739, 27738 },
            ["PAN"] = new HashSet<int> { 6545, 80601 },
            ["SOPA"] = new HashSet<int> { 80602, 80603, 80604 }
        });

    public static ConfiguracionPlatillo SinFormula => new(
        IdPlatillo: 80600,
        TieneFormulaAutorizada: false,
        OpcionesPorTipo: new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["GUARNICION_1"] = new HashSet<int> { 6540 }
        });
}
