using System.Linq.Expressions;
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
    private const int TipoAsignacionBodega = 2;

    private readonly ConfiguracionEntidades entidades = new(configuration);

    public Task<IReadOnlyList<int>> ObtenerBodegasPermitidasAsync(CancellationToken ct = default) =>
        ObtenerBodegasAsync(entidades.OrigenPermitido(), ct);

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

    public async Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosParaLecturaAsync(
        int idEnsamblePos, CancellationToken ct = default)
    {
        var ensamblePos = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.IdBodega, d.Estado, d.Destino })
            .FirstOrDefaultAsync(ct)
            ?? throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");

        var permitidas = await ObtenerBodegasPermitidasAsync(ct);
        if (permitidas.Contains(ensamblePos.IdBodega))
            return (ensamblePos.IdBodega, ensamblePos.Estado);

        var rol = configuration["EnsamblePos:RolRevision"];
        if (string.IsNullOrWhiteSpace(rol))
            rol = RolRevisionPorDefecto;

        if (usuarioActual.TieneRol(rol)
            && ensamblePos.Destino is not null
            && (ensamblePos.Estado == EstadoEnsamblePos.Completado || ensamblePos.Estado == EstadoEnsamblePos.Aplicado))
        {
            var destinos = await ObtenerDestinosAsignadosAsync(ct);
            if (destinos.Contains(ensamblePos.Destino.IdEntidad))
                return (ensamblePos.IdBodega, ensamblePos.Estado);
        }

        throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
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
            throw new AccesoDenegadoException("No tiene el permiso para consultar el historial de ensambles.");
    }

    public const string RolRevisionPorDefecto = "INV_ensamblePos.validar";

    public Task<IReadOnlyList<int>> ObtenerDestinosAsignadosAsync(CancellationToken ct = default) =>
        ObtenerBodegasAsync(entidades.DestinoPermitido(), ct);

    private async Task<IReadOnlyList<int>> ObtenerBodegasAsync(
        Expression<Func<Entidad, bool>> filtroPermitidas, CancellationToken ct)
    {
        if (!Guid.TryParse(usuarioActual.IdUsuarioMix3, out var idUsuario))
            return [];

        var idEmpresa = configuration.GetValue("Mix3:IdEmpresa", 1);

        var asignadas = await db.UsuariosEntidades
            .AsNoTracking()
            .Where(u => u.IdUsuario == idUsuario && u.IdTipo == TipoAsignacionBodega && u.Debaja == null && u.IdEntidad.HasValue)
            .Join(
                db.Entidades.AsNoTracking().Where(e => e.Debaja == null),
                u => u.IdEntidad!.Value,
                e => e.IdEntidad,
                (_, e) => e.IdEntidad)
            .Distinct()
            .ToListAsync(ct);

        var consulta = db.Entidades
            .AsNoTracking()
            .Where(filtroPermitidas)
            .Where(e => e.IdEmpresa == idEmpresa);

        if (asignadas.Count > 0)
            consulta = consulta.Where(e => asignadas.Contains(e.IdEntidad));

        return await consulta
            .Select(e => e.IdEntidad)
            .ToListAsync(ct);
    }

    public async Task<(int IdBodega, EstadoEnsamblePos Estado)> ValidarEnsamblePosParaHistorialRevisionAsync(
        int idEnsamblePos, CancellationToken ct = default)
    {
        ValidarRolRevision();

        var ensamblePos = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.IdBodega, d.Estado, d.Destino })
            .FirstOrDefaultAsync(ct);

        var destinos = await ObtenerDestinosAsignadosAsync(ct);
        var esHistorial = ensamblePos is not null
            && (ensamblePos.Estado == EstadoEnsamblePos.Aplicado || ensamblePos.Estado == EstadoEnsamblePos.Completado);

        if (!esHistorial || ensamblePos!.Destino is null || !destinos.Contains(ensamblePos.Destino.IdEntidad))
        {
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        return (ensamblePos.IdBodega, ensamblePos.Estado);
    }

    public async Task ManejarConflictoConcurrenciaAsync(int idEnsamblePos, CancellationToken ct = default)
    {
        var ensamblePos = await db.EnsamblesPos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new { d.Estado, d.Debaja })
            .FirstOrDefaultAsync(ct);

        if (ensamblePos is null || ensamblePos.Debaja != null)
        {
            throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");
        }

        throw new ReglaNegocioException(ensamblePos.Estado switch
        {
            EstadoEnsamblePos.Aplicado => "El ensamble ya fue aplicado.",
            EstadoEnsamblePos.Completado => "El ensamble ya está completado.",
            _ => "El ensamble fue modificado concurrentemente."
        });
    }
}
