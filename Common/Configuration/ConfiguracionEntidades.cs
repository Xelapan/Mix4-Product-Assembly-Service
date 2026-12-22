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

    /// <summary>Entidades permitidas como destino: suma <c>Destinos:Entidades</c> y las claves numéricas de <c>Destinos</c>.</summary>
    public IReadOnlyList<int> EntidadesDestino =>
        [.. Leer("Destinos:Entidades", []).Concat(MotivosPorDestino.Keys).Distinct()];

    /// <summary>Tipos de movimiento ofrecidos como motivo, en orden (<c>Motivos:Ids</c> o los definidos en <c>Destinos</c>).</summary>
    public IReadOnlyList<int> Motivos =>
        SeccionConfigurada("Motivos:Ids")
            ? Leer("Motivos:Ids", MotivosPorDefecto)
            : MotivosPorDestino is { Count: > 0 } mapa
                ? [.. mapa.Values.SelectMany(v => v).Distinct()]
                : MotivosPorDefecto;

    /// <summary>Motivos permitidos por bodega destino (<c>Destinos:{idDestino}</c>).</summary>
    public IReadOnlyDictionary<int, int[]> MotivosPorDestino => LeerPorDestino();

    /// <summary>
    /// Motivos habilitados para el destino indicado: si <c>Destinos:{idDestino}</c> existe,
    /// usa esa lista; en caso contrario cae a <see cref="Motivos"/>.
    /// </summary>
    public IReadOnlyList<int> MotivosParaDestino(int? idDestino) =>
        idDestino.HasValue && MotivosPorDestino.TryGetValue(idDestino.Value, out var propios)
            ? propios
            : Motivos;

    /// <summary>Indica si <paramref name="idMotivo"/> está permitido para <paramref name="idDestino"/>.</summary>
    public bool MotivoPermitidoParaDestino(int idMotivo, int? idDestino) =>
        idDestino.HasValue
            ? MotivosParaDestino(idDestino).Contains(idMotivo)
            : Motivos.Contains(idMotivo) || MotivosPorDestino.Values.Any(lista => lista.Contains(idMotivo));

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

    private Dictionary<int, int[]> LeerPorDestino()
    {
        var resultado = new Dictionary<int, int[]>();
        var seccion = configuration.GetSection("Destinos");
        foreach (var hijo in seccion.GetChildren())
        {
            if (!int.TryParse(hijo.Key, out var idDestino) || idDestino <= 0) continue;
            var ids = hijo.GetChildren()
                .Select(c => int.TryParse(c.Value, out var id) ? id : (int?)null)
                .OfType<int>()
                .ToArray();
            resultado[idDestino] = ids;
        }
        return resultado;
    }

    private bool SeccionConfigurada(string clave)
    {
        var seccion = configuration.GetSection(clave);
        return seccion.GetChildren().Any() || seccion.Value is not null || ExisteVacia(clave);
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
