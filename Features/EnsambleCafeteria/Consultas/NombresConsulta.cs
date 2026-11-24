using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Presentacion;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas;

/// <summary>
/// Resolución de nombres de MIX3 para las consultas de ensambles: una consulta por
/// conjunto de ids, de solo lectura (<c>AsNoTracking</c>) y sin SQL en texto. Lo que no se encuentra no aparece en el
/// diccionario y quien llama decide el reemplazo (p. ej. mostrar el id).
/// </summary>
internal static class NombresConsulta
{
    /// <summary>
    /// Texto con el que se muestran bodegas y destinos (<c>Gen_Entidad</c>): el código en mayúscula o, sin código,
    /// el nombre en mayúscula (<see cref="CodigoEntidad.Mostrar"/>). Las entidades sin ninguno de los dos no aparecen.
    /// </summary>
    public static async Task<Dictionary<int, string>> EntidadesAsync(
        EnsambleCafDbContext db, IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var filas = await db.Entidades
            .AsNoTracking()
            .Where(e => ids.Contains(e.IdEntidad))
            .Select(e => new { e.IdEntidad, e.Codigo, e.Nombre })
            .ToListAsync(ct);
        return filas
            .Select(f => (f.IdEntidad, Texto: CodigoEntidad.Mostrar(f.Codigo, f.Nombre)))
            .Where(f => f.Texto is not null)
            .ToDictionary(f => f.IdEntidad, f => f.Texto!);
    }

    /// <summary>
    /// Nombre de los responsables (<c>Gen_Entidad</c>). Solo el nombre: el código de la entidad es el código de empleado y las consultas
    /// no lo exponen.
    /// </summary>
    public static async Task<Dictionary<int, string>> ResponsablesAsync(
        EnsambleCafDbContext db, IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var filas = await db.Entidades
            .AsNoTracking()
            .Where(e => ids.Contains(e.IdEntidad) && e.Nombre != null)
            .Select(e => new { e.IdEntidad, Nombre = e.Nombre! })
            .ToListAsync(ct);
        return filas.ToDictionary(f => f.IdEntidad, f => f.Nombre.Trim());
    }

    /// <summary>Nombre de los motivos (<c>Inv_TipoMov</c>).</summary>
    public static async Task<Dictionary<int, string>> MotivosAsync(
        EnsambleCafDbContext db, IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var filas = await db.TiposMovimiento
            .AsNoTracking()
            .Where(t => ids.Contains(t.IdTipoMov))
            .Select(t => new { t.IdTipoMov, t.Nombre })
            .ToListAsync(ct);
        return filas.ToDictionary(f => f.IdTipoMov, f => f.Nombre);
    }

    /// <summary>Nombre de artículos (<c>Gen_Articulo</c>): platillos, opciones y materias primas.</summary>
    public static async Task<Dictionary<int, string>> ArticulosAsync(
        EnsambleCafDbContext db, IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        var filas = await db.Articulos
            .AsNoTracking()
            .Where(a => ids.Contains(a.IdArticulo) && a.Nombre != null)
            .Select(a => new { a.IdArticulo, Nombre = a.Nombre! })
            .ToListAsync(ct);
        return filas.ToDictionary(f => f.IdArticulo, f => f.Nombre);
    }

    /// <summary>
    /// Nombre de los tipos de opción de cada platillo, con la misma fuente que el catálogo de opciones:
    /// <c>Pos_BusquedaOpcion @TipoBusqueda = 1</c> con el alias POS del artículo (la llamada vive en
    /// <see cref="TiposOpcion"/>). Hace una llamada por platillo distinto.
    /// El diccionario interno va por <see cref="ClaveTipoOpcion"/> (el ensamble guarda el id en mayúsculas y sin espacios).
    /// Un platillo sin alias o cuyo procedimiento falla queda con un diccionario vacío: la consulta nunca falla por esto.
    /// </summary>
    public static async Task<Dictionary<int, Dictionary<string, string>>> TiposOpcionAsync(
        EnsambleCafDbContext db, IReadOnlyCollection<int> idsPlatillo, CancellationToken ct)
    {
        var resultado = new Dictionary<int, Dictionary<string, string>>();
        if (idsPlatillo.Count == 0) return resultado;

        var alias = await db.Articulos
            .AsNoTracking()
            .Where(a => idsPlatillo.Contains(a.IdArticulo) && a.AliasPos != null)
            .Select(a => new { a.IdArticulo, a.AliasPos })
            .ToListAsync(ct);

        foreach (var platillo in alias)
        {
            var aliasPos = platillo.AliasPos!.Trim();
            if (aliasPos.Length == 0) continue;

            try
            {
                var tipos = await db.ObtenerTiposOpcionAsync(aliasPos, ct);

                resultado[platillo.IdArticulo] = tipos
                    .GroupBy(t => ClaveTipoOpcion(t.IdOpcionTipo))
                    .ToDictionary(g => g.Key, g => g.First().OpcionTipo);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Solo lectura de un dato de presentación: si el procedimiento no responde se muestra el id del tipo.
            }
        }

        return resultado;
    }

    /// <summary>Clave de comparación de un id de tipo de opción: sin espacios y en mayúsculas.</summary>
    public static string ClaveTipoOpcion(string? idOpcionTipo) => (idOpcionTipo ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>
    /// Nombre de usuario de Mix3 (<c>aspnet_Users</c>). El ensamble guarda el id como texto y la tabla usa
    /// <c>uniqueidentifier</c>, así que se busca con los ids convertidos a <see cref="Guid"/>.
    /// </summary>
    public static async Task<Dictionary<Guid, string>> UsuariosAsync(
        EnsambleCafDbContext db, IEnumerable<string> idsTexto, CancellationToken ct)
    {
        var ids = idsTexto
            .Select(t => Guid.TryParse(t, out var id) ? id : (Guid?)null)
            .OfType<Guid>()
            .Distinct()
            .ToList();
        if (ids.Count == 0) return [];

        var filas = await db.UsuariosMix3
            .AsNoTracking()
            .Where(u => ids.Contains(u.UserId))
            .Select(u => new { u.UserId, u.UserName })
            .ToListAsync(ct);
        return filas.ToDictionary(f => f.UserId, f => f.UserName);
    }

    /// <summary>Nombre con que se muestra al usuario de sistema de la auto-aplicación.</summary>
    public const string NombreSistema = "Sistema";

    /// <summary>Nombre del usuario o, si no hay fila en <c>aspnet_Users</c>, el id tal como está en el ensamble.</summary>
    public static string NombreUsuario(IReadOnlyDictionary<Guid, string> usuarios, string idTexto) =>
        Guid.TryParse(idTexto, out var guid) && usuarios.TryGetValue(guid, out var nombre) ? nombre : idTexto;
}
