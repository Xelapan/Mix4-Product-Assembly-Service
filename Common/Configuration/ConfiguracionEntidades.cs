using System.Linq.Expressions;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Common.Configuration;

/// <summary>
/// Origen, destinos y motivos permitidos, leídos de <see cref="IConfiguration"/> en cada acceso para que un cambio de
/// configuración rija sin reiniciar. Una lista vacía configurada es un valor (nadie permitido) y no cae al defecto;
/// solo la clave ausente usa el defecto.
/// </summary>
public class ConfiguracionEntidades(IConfiguration configuration)
{
    private static readonly int[] OrigenPorDefecto = [5, 3, 6, 7];
    private static readonly int[] MotivosPorDefecto = [1116, 16, 1129, 46, 43];

    /// <summary>Tipos de entidad de las bodegas de origen (<c>Origen:TiposEntidad</c>).</summary>
    public IReadOnlyList<int> TiposOrigen => Leer("Origen:TiposEntidad", OrigenPorDefecto);

    /// <summary>Tipos de entidad permitidos como destino (<c>Destinos:TiposEntidad</c>); por defecto ninguno.</summary>
    public IReadOnlyList<int> TiposDestino => Leer("Destinos:TiposEntidad", []);

    /// <summary>Entidades permitidas como destino aunque su tipo no lo esté (<c>Destinos:Entidades</c>).</summary>
    public IReadOnlyList<int> EntidadesDestino => Leer("Destinos:Entidades", []);

    /// <summary>Tipos de movimiento ofrecidos como motivo, en orden (<c>Motivos:Ids</c>).</summary>
    public IReadOnlyList<int> Motivos => Leer("Motivos:Ids", MotivosPorDefecto);

    /// <summary>
    /// Entidad de alta que es bodega de origen válida: de un tipo configurado en <c>Origen:TiposEntidad</c>.
    /// </summary>
    public Expression<Func<Entidad, bool>> OrigenPermitido()
    {
        var tipos = TiposOrigen.ToArray();
        return e => e.Debaja == null && e.IdTipoEntidad.HasValue && tipos.Contains(e.IdTipoEntidad.Value);
    }

    /// <summary>
    /// Entidad de alta que es destino válido: de un tipo permitido o listada en <c>Destinos:Entidades</c>.
    /// Se devuelve como expresión para que la misma regla filtre en SQL el catálogo y la validación.
    /// </summary>
    public Expression<Func<Entidad, bool>> DestinoPermitido()
    {
        var tipos = TiposDestino.ToArray();
        var entidades = EntidadesDestino.ToArray();
        return e => e.Debaja == null
            && ((e.IdTipoEntidad.HasValue && tipos.Contains(e.IdTipoEntidad.Value)) || entidades.Contains(e.IdEntidad));
    }

    private int[] Leer(string clave, int[] porDefecto)
    {
        var seccion = configuration.GetSection(clave);
        var hijos = seccion.GetChildren().ToList();
        if (hijos.Count > 0)
            return [.. hijos.Select(h => int.Parse(h.Value!))];

        // Un arreglo [] llega sin hijos pero con valor presente (cadena vacía o null en el JSON): sigue siendo «configurado».
        return seccion.Value is not null || ExisteVacia(clave) ? [] : porDefecto;
    }

    private bool ExisteVacia(string clave) =>
        configuration is IConfigurationRoot raiz
        && raiz.Providers.Any(p => p.TryGet(clave, out _));
}
