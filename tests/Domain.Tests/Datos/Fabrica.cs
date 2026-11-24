using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;

namespace Domain.Tests.Datos;

/// <summary>Atajos para armar los datos de prueba.</summary>
internal static class Fabrica
{
    public static ItemSolicitado Item(int idArticulo, decimal cantidad) => new(idArticulo, new Cantidad(cantidad));

    /// <summary>Insumo tal como lo entrega el SP: la cantidad se pasa cruda y se redondea al construir.</summary>
    public static Insumo Insumo(int id, string nombre, decimal cantidadCruda, decimal costo,
                                bool gasto = false, bool? control = true, decimal precio = 0m) =>
        new(id, nombre, new Cantidad(cantidadCruda), new Monto(costo), new Monto(precio), gasto, control);

    public static FormulacionArticulo Formula(params Insumo[] insumos) => new(1, insumos);

    public static ArticuloCatalogo Articulo(int id, string nombre, decimal costo = 0m, decimal precio = 0m) =>
        new(id, nombre, new Monto(costo), new Monto(precio));

    public static IReadOnlyDictionary<int, Cantidad> Existencias(params (int Id, decimal Cantidad)[] filas) =>
        filas.ToDictionary(f => f.Id, f => new Cantidad(f.Cantidad));
}
