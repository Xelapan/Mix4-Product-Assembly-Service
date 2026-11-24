using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

public class Renglon
{
    private readonly List<OpcionElegida> _opciones = [];

    public int IdRenglon { get; internal set; }
    public int IdEnsamblePos { get; internal set; }
    public int IdPlatillo { get; internal set; }
    public Cantidad Cantidad { get; internal set; }
    public FirmaRenglon Firma { get; internal set; } = null!;
    public IReadOnlyList<OpcionElegida> Opciones => _opciones.AsReadOnly();

    internal Renglon() { }

    internal Renglon(int idRenglon, int idEnsamblePos, int idPlatillo, Cantidad cantidad, FirmaRenglon firma, IEnumerable<OpcionElegida> opciones)
    {
        IdRenglon = idRenglon;
        IdEnsamblePos = idEnsamblePos;
        IdPlatillo = idPlatillo;
        Cantidad = cantidad;
        Firma = firma;
        _opciones.AddRange(opciones);
    }

    /// <summary>Plato fuerte × cantidad y cada opción elegida × cantidad.</summary>
    public static IReadOnlyList<ItemSolicitado> ItemsDe(int idPlatillo, Cantidad cantidad, IEnumerable<OpcionElegida> opciones) =>
        opciones
            .Select(o => new ItemSolicitado(o.IdArticulo, cantidad))
            .Prepend(new ItemSolicitado(idPlatillo, cantidad))
            .ToList()
            .AsReadOnly();

    internal void ActualizarOpciones(IEnumerable<OpcionElegida> opciones)
    {
        _opciones.Clear();
        _opciones.AddRange(opciones);
    }
}
