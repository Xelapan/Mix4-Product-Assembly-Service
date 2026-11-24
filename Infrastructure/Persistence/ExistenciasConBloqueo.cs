using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Existencias por bodega leídas con <c>UPDLOCK, HOLDLOCK</c>. Dentro
/// de la transacción del comando, las filas leídas (y el rango de las que no existen) quedan bloqueadas hasta el commit,
/// de modo que nadie más las lea para escribirlas ni inserte la misma existencia. Sin fila = no aparece (= 0).
/// </summary>
/// <remarks>
/// Única SQL en string de las consultas de inventario: EF Core no tiene hints de tabla. Se compone con LINQ y la consulta
/// queda parametrizada. Las filas se piden ordenadas por artículo para bloquear siempre en el mismo orden.
/// </remarks>
public sealed class ExistenciasConBloqueo(EnsambleCafDbContext db) : IExistencias
{
    public async Task<IReadOnlyDictionary<int, Cantidad>> ObtenerAsync(
        int idBodega, IReadOnlyCollection<int> idsArticulo, CancellationToken ct)
    {
        var ids = idsArticulo.ToList();
        if (ids.Count == 0)
            return new Dictionary<int, Cantidad>();

        var filas = await db.Existencias
            .FromSql($"SELECT IdEntidad, IdArticulo, Cantidad FROM Inv_Existencias WITH (UPDLOCK, HOLDLOCK)")
            .Where(e => e.IdEntidad == idBodega && ids.Contains(e.IdArticulo))
            .OrderBy(e => e.IdArticulo)
            .AsNoTracking()
            .Select(e => new { e.IdArticulo, e.Cantidad })
            .ToListAsync(ct);

        return filas.ToDictionary(e => e.IdArticulo, e => new Cantidad(e.Cantidad));
    }
}
