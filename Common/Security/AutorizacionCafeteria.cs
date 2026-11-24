using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Common.Security;

public class AutorizacionCafeteria(
    EnsambleCafDbContext db,
    IUsuarioActual usuarioActual,
    IConfiguration configuration) : IAutorizacionCafeteria
{
    private readonly ConfiguracionEntidades entidades = new(configuration);

    public async Task<IReadOnlyList<int>> ObtenerBodegasPermitidasAsync(CancellationToken ct = default)
    {
        var idUsuario = usuarioActual.IdUsuarioMix3;
        var idEmpresa = configuration.GetValue("Mix3:IdEmpresa", 1);
        var tiposOrigen = entidades.TiposOrigen;

        // Gen_BusquedaBodegas (TipoBusqueda = 2) recibe un solo tipo de entidad: una llamada por tipo configurado
        var idsSp = new HashSet<int>();
        foreach (var tipo in tiposOrigen.Distinct())
        {
            var filasSp = await db.Set<BodegaUsuarioFila>()
                .FromSql($"exec Gen_BusquedaBodegas @TipoBusqueda = 2, @IdUsuario = {idUsuario}, @IdEmpresa = {idEmpresa}, @IdTipoEntidad = {tipo}")
                .AsNoTracking()
                .ToListAsync(ct);
            idsSp.UnionWith(filasSp.Select(f => f.IdEntidad));
        }

        if (idsSp.Count == 0)
            return [];

        // Filtro adicional en LINQ sobre Gen_Entidad para garantizar un tipo configurado y Debaja == null
        // (el SP en caso de no tener bodegas asignadas devuelve todas las bodegas de la empresa sin filtrar tipo)
        var ids = idsSp.ToList();
        var bodegasPermitidas = await db.Entidades
            .AsNoTracking()
            .Where(e => ids.Contains(e.IdEntidad) && e.IdTipoEntidad.HasValue
                && tiposOrigen.Contains(e.IdTipoEntidad.Value) && e.Debaja == null)
            .Select(e => e.IdEntidad)
            .ToListAsync(ct);

        return bodegasPermitidas;
    }

    public async Task ValidarBodegaAsync(int idBodega, CancellationToken ct = default)
    {
        var permitidas = await ObtenerBodegasPermitidasAsync(ct);
        if (!permitidas.Contains(idBodega))
        {
            throw new AccesoDenegadoException($"No tiene permisos sobre la bodega {idBodega}.");
        }
    }

    public async Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosAsync(int idEnsamblePos, CancellationToken ct = default)
    {
        var ensamblePos = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.IdBodega, d.Estado })
            .FirstOrDefaultAsync(ct);

        if (ensamblePos == null)
        {
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        var permitidas = await ObtenerBodegasPermitidasAsync(ct);
        if (!permitidas.Contains(ensamblePos.IdBodega))
        {
            // Los ensambles de bodegas ajenas son invisibles (NoEncontradoException)
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        return (ensamblePos.IdBodega, ensamblePos.Estado);
    }

    public async Task<EnsamblePos> CargarEnsamblePosAsync(int idEnsamblePos, CancellationToken ct = default)
    {
        var ensamblePos = await db.EnsamblesPos
            .Include(d => d.Renglones)
            .ThenInclude(r => r.Opciones)
            .FirstOrDefaultAsync(d => d.IdEnsamblePos == idEnsamblePos, ct);

        if (ensamblePos == null)
        {
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        var permitidas = await ObtenerBodegasPermitidasAsync(ct);
        if (!permitidas.Contains(ensamblePos.IdBodega))
        {
            // Los ensambles de bodegas ajenas son invisibles (NoEncontradoException)
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        return ensamblePos;
    }

    public void ValidarRolRevision()
    {
        var rol = configuration["EnsamblePos:RolRevision"];
        if (string.IsNullOrWhiteSpace(rol))
            rol = RolRevisionPorDefecto;

        if (!usuarioActual.TieneRol(rol))
            throw new AccesoDenegadoException("No tiene el permiso para revisar ensambles.");
    }

    public const string RolRevisionPorDefecto = "INV_ensamblePos.Validar";

    public async Task<IReadOnlyList<int>> ObtenerDestinosAsignadosAsync(CancellationToken ct = default)
    {
        // Gen_BusquedaBodegas con TipoBusqueda = 4 devuelve las bodegas asignadas al usuario de los tipos que reciben ensambles
        // (tienda, cafetería, departamento, departamento con bodega, unidad de negocios), p. ej. GESTION TALENTO HUMANO (tipo 13).
        var idUsuario = usuarioActual.IdUsuarioMix3;
        var idEmpresa = configuration.GetValue("Mix3:IdEmpresa", 1);
        var filas = await db.Set<BodegaUsuarioFila>()
            .FromSql($"exec Gen_BusquedaBodegas @TipoBusqueda = 4, @IdUsuario = {idUsuario}, @IdEmpresa = {idEmpresa}")
            .AsNoTracking()
            .ToListAsync(ct);

        return filas.Select(f => f.IdEntidad).Distinct().ToList();
    }

    public async Task<int> ValidarEnsamblePosParaRevisionAsync(int idEnsamblePos, CancellationToken ct = default)
    {
        ValidarRolRevision();

        var ensamblePos = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.IdBodega, d.Estado, d.Destino })
            .FirstOrDefaultAsync(ct);

        var destinos = await ObtenerDestinosAsignadosAsync(ct);
        if (ensamblePos?.Destino is null || ensamblePos.Estado != EstadoEnsamblePos.EnRevision
            || !destinos.Contains(ensamblePos.Destino.IdEntidad))
        {
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        return ensamblePos.IdBodega;
    }

    public async Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosParaHistorialRevisionAsync(
        int idEnsamblePos, CancellationToken ct = default)
    {
        ValidarRolRevision();

        var ensamblePos = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.IdBodega, d.Estado, d.Destino, d.FechaRevision })
            .FirstOrDefaultAsync(ct);

        var destinos = await ObtenerDestinosAsignadosAsync(ct);
        var esHistorial = ensamblePos is not null
            && (ensamblePos.Estado == EstadoEnsamblePos.Aplicado
                || (ensamblePos.Estado == EstadoEnsamblePos.Borrador && ensamblePos.FechaRevision != null));

        if (!esHistorial || ensamblePos!.Destino is null || !destinos.Contains(ensamblePos.Destino.IdEntidad))
        {
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        return (ensamblePos.IdBodega, ensamblePos.Estado);
    }

    public async Task<EnsamblePos> CargarEnsamblePosParaRevisionAsync(int idEnsamblePos, CancellationToken ct = default)
    {
        ValidarRolRevision();

        var ensamblePos = await db.EnsamblesPos
            .Include(d => d.Renglones)
            .ThenInclude(r => r.Opciones)
            .FirstOrDefaultAsync(d => d.IdEnsamblePos == idEnsamblePos, ct);

        var destinos = await ObtenerDestinosAsignadosAsync(ct);
        if (ensamblePos?.Destino is null || !destinos.Contains(ensamblePos.Destino.IdEntidad))
        {
            // Un ensamble de otro destino es invisible: igual que uno inexistente.
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        return ensamblePos;
    }

    public async Task ManejarConflictoConcurrenciaAsync(int idEnsamblePos, CancellationToken ct = default)
    {
        var ensamblePos = await db.EnsamblesPos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.Estado, d.Debaja, d.AplicadoAutomatico, Rechazado = d.MotivoRechazo != null })
            .FirstOrDefaultAsync(ct);

        if (ensamblePos is null || ensamblePos.Debaja != null)
        {
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        // Quien llegó primero cuenta: se dice qué le pasó al ensamble para que el segundo no lo repita.
        throw new ReglaNegocioException(ensamblePos.Estado switch
        {
            EstadoEnsamblePos.Aplicado when ensamblePos.AplicadoAutomatico => "El ensamble ya fue aplicado automáticamente.",
            EstadoEnsamblePos.Aplicado => "El ensamble ya fue validado y aplicado.",
            EstadoEnsamblePos.EnRevision => "El ensamble ya está en revisión.",
            EstadoEnsamblePos.Borrador when ensamblePos.Rechazado => "El ensamble ya fue rechazado.",
            _ => "El ensamble fue modificado concurrentemente."
        });
    }
}
