using mix4_product_assembly_service.Domain.Comun;
using static Domain.Tests.Datos.EnsamblePos1052;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Datos;

/// <summary>Cafeteria Parque Central (Id 269), variante bloqueada del ensamble 1052.</summary>
internal static class ParqueCentral
{
    public const int Id = 269;

    /// <summary>
    /// Pan Q0.50 = 0.00000 es dato del ensamble; las cifras derivadas están en EnsamblePos1053Tests.
    /// </summary>
    public static IReadOnlyDictionary<int, Cantidad> Existencias { get; } = Fabrica.Existencias(
        (PanQ050, 0.00000m),
        (Pechuga, 1000m), (Tocino, 1000m), (ChuletaAhumada, 1000m), (EsenciaLimon, 1000m), (Lechuga, 1000m),
        (Tomate, 1000m), (Aderezo, 1000m), (Relleno, 1000m), (Cebolla, 1000m), (Aceite, 1000m),
        (Zanahoria, 1000m), (ArrozPrecocido, 1000m), (SalsaVino, 1000m));
}
