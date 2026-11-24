using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Puertos;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>Responsables desde <c>Gen_Entidad</c>: entidades de tipo empleado, de alta, cuyo código es el código de empleado.</summary>
public sealed class Responsables(EnsambleCafDbContext db) : IResponsables
{
    private const int TipoEmpleado = 8;

    public async Task<Responsable?> BuscarPorCodigoAsync(string codigoEmpleado, CancellationToken ct)
    {
        var codigo = codigoEmpleado.Trim();
        if (codigo.Length == 0)
            return null;

        // El código se guarda sin normalizar: se recorta también en la base. Un mismo código puede estar repetido y manda la
        // entidad más reciente.
        var entidad = await db.Entidades
            .AsNoTracking()
            .Where(e => e.Codigo != null && e.Codigo.Trim() == codigo
                        && e.IdTipoEntidad == TipoEmpleado && e.Debaja == null)
            .OrderByDescending(e => e.IdEntidad)
            .Select(e => new { e.IdEntidad, e.Nombre })
            .FirstOrDefaultAsync(ct);

        return entidad is null ? null : new Responsable(entidad.IdEntidad, (entidad.Nombre ?? string.Empty).Trim());
    }

    public async Task<Responsable?> BuscarPorIdAsync(int idEntidad, CancellationToken ct)
    {
        var entidad = await db.Entidades
            .AsNoTracking()
            .Where(e => e.IdEntidad == idEntidad && e.IdTipoEntidad == TipoEmpleado && e.Debaja == null)
            .Select(e => new { e.IdEntidad, e.Nombre })
            .FirstOrDefaultAsync(ct);

        return entidad is null ? null : new Responsable(entidad.IdEntidad, (entidad.Nombre ?? string.Empty).Trim());
    }
}
