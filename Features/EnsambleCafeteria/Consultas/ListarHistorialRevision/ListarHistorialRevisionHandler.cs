using AutoMapper;
using AutoMapper.QueryableExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarHistorialRevision;

/// <summary>
/// Listado paginado del historial de revisión para el revisor de destino (solo lectura, <c>AsNoTracking</c>):
/// ensambles aplicados (validados manualmente o auto-aplicados) y rechazados (borradores con <c>FechaRevision != null</c>).
/// </summary>
public class ListarHistorialRevisionHandler(
    EnsambleCafDbContext db,
    IAutorizacionCafeteria autorizacion,
    ConfiguracionEntidades configuracionEntidades,
    IMapper mapper) : IRequestHandler<ListarHistorialRevisionQuery, ListadoHistorialRevisionDto>
{
    public async Task<ListadoHistorialRevisionDto> Handle(ListarHistorialRevisionQuery request, CancellationToken ct)
    {
        autorizacion.ValidarRolRevision();

        var destinosAsignadosIds = await autorizacion.ObtenerDestinosAsignadosAsync(ct);

        var destinosAsignados = destinosAsignadosIds.Count == 0
            ? []
            : (await db.Entidades
                .AsNoTracking()
                .Where(e => destinosAsignadosIds.Contains(e.IdEntidad))
                .ProjectTo<BodegaDto>(mapper.ConfigurationProvider)
                .ToListAsync(ct)).ParaMostrar();

        var tiposOrigen = configuracionEntidades.TiposOrigen;
        var bodegasOrigen = (await db.Entidades
            .AsNoTracking()
            .Where(e => e.IdTipoEntidad.HasValue && tiposOrigen.Contains(e.IdTipoEntidad.Value) && e.Debaja == null)
            .ProjectTo<BodegaDto>(mapper.ConfigurationProvider)
            .ToListAsync(ct)).ParaMostrar();

        IReadOnlyList<int> destinosFiltroIds;
        if (request.Destinos is { Length: > 0 } destinosPedidos)
        {
            var distintas = destinosPedidos.Distinct().ToList();
            var ajeno = distintas.FirstOrDefault(id => !destinosAsignadosIds.Contains(id));
            if (ajeno != 0)
                throw new AccesoDenegadoException($"No tiene permisos sobre el destino {ajeno}.");
            destinosFiltroIds = distintas;
        }
        else
        {
            destinosFiltroIds = destinosAsignadosIds;
        }

        var vacia = new ListadoHistorialRevisionDto(
            request.Pagina, request.Tamano, 0, [], ResumenHistorialRevisionDto.Vacio, destinosAsignados, bodegasOrigen);

        if (destinosFiltroIds.Count == 0)
            return vacia;

        var destinosFiltro = destinosFiltroIds.Select(id => new BodegaDestino(id)).ToList();

        var inicio = request.FechaInicio!.Value.ToDateTime(TimeOnly.MinValue);
        var finExclusivo = request.FechaFin!.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var tipoFecha = request.TipoFecha.ToLowerInvariant();

        var query = db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.Destino != null && destinosFiltro.Contains(d.Destino))
            .Where(d => d.Estado == EstadoEnsamblePos.Aplicado
                        || (d.Estado == EstadoEnsamblePos.Borrador && d.FechaRevision != null));

        query = tipoFecha switch
        {
            ListarHistorialRevisionQuery.TipoFechaCreacion =>
                query.Where(d => d.Fecha >= inicio && d.Fecha < finExclusivo),
            ListarHistorialRevisionQuery.TipoFechaEnvio =>
                query.Where(d => d.FechaEnvio >= inicio && d.FechaEnvio < finExclusivo),
            ListarHistorialRevisionQuery.TipoFechaAplicacion =>
                query.Where(d => d.FechaAplicado >= inicio && d.FechaAplicado < finExclusivo),
            _ =>
                query.Where(d => (d.FechaRevision ?? d.FechaAplicado) >= inicio
                                 && (d.FechaRevision ?? d.FechaAplicado) < finExclusivo)
        };

        if (request.Bodegas is { Length: > 0 } bodegas)
        {
            var bodegasDistintas = bodegas.Distinct().ToList();
            query = query.Where(d => bodegasDistintas.Contains(d.IdBodega));
        }

        if (request.IdDestino is { } idDestino)
        {
            if (!destinosFiltroIds.Contains(idDestino))
                return vacia;
            var destino = new BodegaDestino(idDestino);
            query = query.Where(d => d.Destino == destino);
        }

        if (!string.IsNullOrEmpty(request.Estado))
        {
            if (string.Equals(request.Estado, "Aplicado", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(d => d.Estado == EstadoEnsamblePos.Aplicado);
            }
            else
            {
                query = query.Where(d => d.Estado == EstadoEnsamblePos.Borrador && d.FechaRevision != null);
            }
        }

        if (request.AplicadoAutomatico is { } aplicadoAuto)
            query = query.Where(d => d.AplicadoAutomatico == aplicadoAuto);

        if (request.IdEnsamblePos is { } idEnsamblePos)
            query = query.Where(d => d.IdEnsamblePos == idEnsamblePos);

        if (!string.IsNullOrEmpty(request.IdUsuarioMix3))
        {
            var idUsuario = Guid.Parse(request.IdUsuarioMix3).ToString("D").ToLowerInvariant();
            query = query.Where(d => d.IdUsuario == idUsuario);
        }

        if (request.IdUsuarioMix4 is { } idUsuarioMix4)
            query = query.Where(d => d.IdUsuarioMix4 == idUsuarioMix4);

        if (request.IdMotivo is { } idMotivo)
        {
            Motivo motivo;
            try { motivo = Motivo.De(idMotivo); }
            catch (ReglaNegocioException) { return vacia; }
            query = query.Where(d => d.Motivo == motivo);
        }

        if (request.IdMovimiento is { } idMovimiento)
            query = query.Where(d =>
                d.IdEgreso == idMovimiento || d.IdIngreso == idMovimiento
                || d.IdRecepcion == idMovimiento || d.IdEntrega == idMovimiento
                || d.IdMovimientoMotivo == idMovimiento);

        if (!string.IsNullOrWhiteSpace(request.Usuario))
        {
            var patron = $"%{EscaparComodinesLike(request.Usuario.Trim())}%";
            query = query.Where(d => db.UsuariosMix3.Any(u =>
                u.UserId.ToString().ToLower() == d.IdUsuario && EF.Functions.Like(u.UserName, patron, "\\")));
        }

        if (!string.IsNullOrWhiteSpace(request.UsuarioRevision))
        {
            var limpio = request.UsuarioRevision.Trim();
            var coincideSistema = NombresConsulta.NombreSistema.Contains(limpio, StringComparison.OrdinalIgnoreCase);
            var patron = $"%{EscaparComodinesLike(limpio)}%";
            query = coincideSistema
                ? query.Where(d => d.AplicadoAutomatico || (d.IdUsuarioRevision != null && db.UsuariosMix3.Any(u =>
                    u.UserId.ToString().ToLower() == d.IdUsuarioRevision && EF.Functions.Like(u.UserName, patron, "\\"))))
                : query.Where(d => !d.AplicadoAutomatico && d.IdUsuarioRevision != null && db.UsuariosMix3.Any(u =>
                    u.UserId.ToString().ToLower() == d.IdUsuarioRevision && EF.Functions.Like(u.UserName, patron, "\\")));
        }

        if (!string.IsNullOrWhiteSpace(request.Responsable))
        {
            var patron = $"%{EscaparComodinesLike(request.Responsable.Trim())}%";
            query = query.Where(d => db.Entidades.Any(e =>
                e.IdEntidad == d.IdResponsable && EF.Functions.Like(e.Nombre!, patron, "\\")));
        }

        var filas = query.Select(d => new HistorialRevisionFila
        {
            IdEnsamblePos = d.IdEnsamblePos,
            IdBodega = d.IdBodega,
            Fecha = d.Fecha,
            FechaAplicado = d.FechaAplicado,
            IdUsuario = d.IdUsuario,
            IdUsuarioMix4 = d.IdUsuarioMix4,
            IdUsuarioEnvio = d.IdUsuarioEnvio,
            FechaEnvio = d.FechaEnvio,
            IdUsuarioRevision = d.IdUsuarioRevision,
            FechaRevision = d.FechaRevision,
            MotivoRechazo = d.MotivoRechazo,
            AplicadoAutomatico = d.AplicadoAutomatico,
            Estado = d.Estado,
            Motivo = d.Motivo,
            Destino = d.Destino,
            Renglones = d.Renglones.Count(),
            Costo = db.MovimientosInventario
                .Where(m => m.IdMovInventario == d.IdIngreso)
                .Select(m => (decimal?)m.TotalCosto)
                .FirstOrDefault(),
            IdEgreso = d.IdEgreso,
            IdIngreso = d.IdIngreso,
            IdRecepcion = d.IdRecepcion,
            IdEntrega = d.IdEntrega,
            IdMovimientoMotivo = d.IdMovimientoMotivo,
            IdResponsable = d.IdResponsable
        });

        if (request.RenglonesMin is { } renglonesMin)
            filas = filas.Where(f => f.Renglones >= renglonesMin);
        if (request.RenglonesMax is { } renglonesMax)
            filas = filas.Where(f => f.Renglones <= renglonesMax);
        if (request.CostoMin is { } costoMin)
            filas = filas.Where(f => f.Costo >= costoMin);
        if (request.CostoMax is { } costoMax)
            filas = filas.Where(f => f.Costo <= costoMax);

        var total = await filas.CountAsync(ct);
        var resumen = await ResumirAsync(filas, ct);
        var campo = request.OrdenarPor?.ToLowerInvariant();
        var pagina = campo is "bodega" or "usuario" or "usuarioenvio" or "usuariorevision" or "responsable" or "motivo" or "destino"
            ? await PaginaOrdenadaPorNombreAsync(filas, campo, request, ct)
            : await Ordenar(filas, campo, request.Descendente, tipoFecha)
                .Skip((request.Pagina - 1) * request.Tamano)
                .Take(request.Tamano)
                .ToListAsync(ct);

        await CompletarNombresAsync(pagina, ct);

        var elementos = pagina.Select(Mapear).ToList();
        return new ListadoHistorialRevisionDto(
            request.Pagina, request.Tamano, total, elementos, resumen, destinosAsignados, bodegasOrigen);
    }

    private static HistorialRevisionItemDto Mapear(HistorialRevisionFila f) => new()
    {
        IdEnsamblePos = f.IdEnsamblePos,
        IdBodega = f.IdBodega,
        Bodega = f.Bodega,
        Fecha = f.Fecha,
        FechaAplicado = f.FechaAplicado,
        IdUsuarioMix3 = f.IdUsuario,
        IdUsuarioMix4 = f.IdUsuarioMix4,
        Usuario = f.Usuario,
        UsuarioEnvio = f.UsuarioEnvio,
        FechaEnvio = f.FechaEnvio,
        UsuarioRevision = f.UsuarioRevision,
        FechaRevision = f.FechaRevision,
        MotivoRechazo = f.MotivoRechazo,
        AplicadoAutomatico = f.AplicadoAutomatico,
        IdMotivo = f.Motivo is null ? null : (int)f.Motivo.Valor,
        Motivo = f.MotivoNombre,
        IdDestino = f.Destino is null ? null : f.Destino.IdEntidad,
        Destino = f.DestinoNombre,
        Renglones = f.Renglones,
        Costo = f.Costo,
        Estado = f.Estado.ToString(),
        IdEgreso = f.IdEgreso,
        IdIngreso = f.IdIngreso,
        IdRecepcion = f.IdRecepcion,
        IdEntrega = f.IdEntrega,
        IdMovimientoMotivo = f.IdMovimientoMotivo,
        IdResponsable = f.IdResponsable,
        Responsable = f.ResponsableNombre
    };

    private static IOrderedQueryable<HistorialRevisionFila> Ordenar(
        IQueryable<HistorialRevisionFila> filas, string? campo, bool desc, string tipoFecha)
    {
        IOrderedQueryable<HistorialRevisionFila> o = campo switch
        {
            null => tipoFecha switch
            {
                ListarHistorialRevisionQuery.TipoFechaCreacion => filas.OrderByDescending(f => f.Fecha),
                ListarHistorialRevisionQuery.TipoFechaEnvio => filas.OrderBy(f => f.FechaEnvio == null).ThenByDescending(f => f.FechaEnvio),
                ListarHistorialRevisionQuery.TipoFechaAplicacion => filas.OrderBy(f => f.FechaAplicado == null).ThenByDescending(f => f.FechaAplicado),
                _ => filas.OrderBy(f => (f.FechaRevision ?? f.FechaAplicado) == null).ThenByDescending(f => f.FechaRevision ?? f.FechaAplicado)
            },
            "idensamblepos" => desc ? filas.OrderByDescending(f => f.IdEnsamblePos) : filas.OrderBy(f => f.IdEnsamblePos),
            "fecha" => desc ? filas.OrderByDescending(f => f.Fecha) : filas.OrderBy(f => f.Fecha),
            "fechaenvio" => desc
                ? filas.OrderBy(f => f.FechaEnvio == null).ThenByDescending(f => f.FechaEnvio)
                : filas.OrderBy(f => f.FechaEnvio == null).ThenBy(f => f.FechaEnvio),
            "fecharevision" => desc
                ? filas.OrderBy(f => f.FechaRevision == null).ThenByDescending(f => f.FechaRevision)
                : filas.OrderBy(f => f.FechaRevision == null).ThenBy(f => f.FechaRevision),
            "fechaaplicado" => desc
                ? filas.OrderBy(f => f.FechaAplicado == null).ThenByDescending(f => f.FechaAplicado)
                : filas.OrderBy(f => f.FechaAplicado == null).ThenBy(f => f.FechaAplicado),
            "renglones" => desc ? filas.OrderByDescending(f => f.Renglones) : filas.OrderBy(f => f.Renglones),
            "costo" => desc
                ? filas.OrderBy(f => f.Costo == null).ThenByDescending(f => f.Costo)
                : filas.OrderBy(f => f.Costo == null).ThenBy(f => f.Costo),
            "aplicadoautomatico" => desc
                ? filas.OrderByDescending(f => f.AplicadoAutomatico)
                : filas.OrderBy(f => f.AplicadoAutomatico),
            _ => desc ? filas.OrderByDescending(f => f.Estado) : filas.OrderBy(f => f.Estado)
        };
        return o.ThenByDescending(f => f.IdEnsamblePos);
    }

    private async Task<List<HistorialRevisionFila>> PaginaOrdenadaPorNombreAsync(
        IQueryable<HistorialRevisionFila> filas, string campo, ListarHistorialRevisionQuery request, CancellationToken ct)
    {
        var claves = await filas
            .Select(f => new
            {
                f.IdEnsamblePos, f.IdBodega, f.IdUsuario, f.IdUsuarioEnvio,
                f.IdUsuarioRevision, f.AplicadoAutomatico, f.IdResponsable, f.Motivo, f.Destino
            })
            .ToListAsync(ct);

        var idsEntidad = claves.Select(c => c.IdBodega)
            .Concat(claves.Where(c => c.Destino is not null).Select(c => c.Destino!.IdEntidad))
            .Distinct().ToList();
        var entidades = campo is "bodega" or "destino" ? await NombresConsulta.EntidadesAsync(db, idsEntidad, ct) : [];
        var motivos = campo == "motivo"
            ? await NombresConsulta.MotivosAsync(db,
                claves.Where(c => c.Motivo is not null).Select(c => (int)c.Motivo!.Valor).Distinct().ToList(), ct)
            : [];
        var usuarios = campo is "usuario" or "usuarioenvio" or "usuariorevision"
            ? await NombresConsulta.UsuariosAsync(db,
                claves.SelectMany(c => new[] { c.IdUsuario, c.IdUsuarioEnvio, c.IdUsuarioRevision }).OfType<string>(), ct)
            : [];
        var responsables = campo == "responsable"
            ? await NombresConsulta.ResponsablesAsync(db,
                claves.Where(c => c.IdResponsable is not null).Select(c => c.IdResponsable!.Value).Distinct().ToList(), ct)
            : [];

        string? Texto(dynamic c) => campo switch
        {
            "bodega" => entidades.GetValueOrDefault((int)c.IdBodega) ?? string.Empty,
            "destino" => c.Destino is null ? null : entidades.GetValueOrDefault(((BodegaDestino)c.Destino).IdEntidad),
            "motivo" => c.Motivo is null ? null : motivos.GetValueOrDefault((int)((Motivo)c.Motivo).Valor) ?? ((Motivo)c.Motivo).Nombre,
            "usuario" => NombresConsulta.NombreUsuario(usuarios, (string)c.IdUsuario),
            "usuarioenvio" => c.IdUsuarioEnvio is null ? null : NombresConsulta.NombreUsuario(usuarios, (string)c.IdUsuarioEnvio),
            "usuariorevision" => c.IdUsuarioRevision is null
                ? null
                : ((bool)c.AplicadoAutomatico ? NombresConsulta.NombreSistema : NombresConsulta.NombreUsuario(usuarios, (string)c.IdUsuarioRevision)),
            _ => c.IdResponsable is int r ? responsables.GetValueOrDefault(r) : null
        };

        var conTexto = claves
            .Select(c => (c.IdEnsamblePos, Texto: (string?)Texto(c)))
            .ToList();
        var ordenadas = request.Descendente
            ? conTexto.OrderBy(x => x.Texto is null).ThenByDescending(x => x.Texto, StringComparer.OrdinalIgnoreCase)
            : conTexto.OrderBy(x => x.Texto is null).ThenBy(x => x.Texto, StringComparer.OrdinalIgnoreCase);

        var ids = ordenadas.ThenByDescending(x => x.IdEnsamblePos)
            .Skip((request.Pagina - 1) * request.Tamano)
            .Take(request.Tamano)
            .Select(x => x.IdEnsamblePos)
            .ToList();

        var filasPagina = await filas.Where(f => ids.Contains(f.IdEnsamblePos)).ToListAsync(ct);
        return ids.Select(id => filasPagina.First(f => f.IdEnsamblePos == id)).ToList();
    }

    private static async Task<ResumenHistorialRevisionDto> ResumirAsync(
        IQueryable<HistorialRevisionFila> filas, CancellationToken ct)
    {
        var grupos = await filas
            .GroupBy(f => new { f.Estado, f.AplicadoAutomatico })
            .Select(g => new
            {
                g.Key.Estado,
                g.Key.AplicadoAutomatico,
                Total = g.Count(),
                Costo = g.Sum(f => f.Costo ?? 0m)
            })
            .ToListAsync(ct);

        var validados = grupos.Where(g => g.Estado == EstadoEnsamblePos.Aplicado && !g.AplicadoAutomatico).Sum(g => g.Total);
        var autoAplicados = grupos.Where(g => g.Estado == EstadoEnsamblePos.Aplicado && g.AplicadoAutomatico).Sum(g => g.Total);
        var rechazados = grupos.Where(g => g.Estado == EstadoEnsamblePos.Borrador).Sum(g => g.Total);
        var costoAplicado = grupos.Where(g => g.Estado == EstadoEnsamblePos.Aplicado).Sum(g => g.Costo);

        return new ResumenHistorialRevisionDto(
            TotalAplicados: validados + autoAplicados,
            TotalValidados: validados,
            TotalAutoAplicados: autoAplicados,
            TotalRechazados: rechazados,
            CostoAplicado: Redondeo.A5(costoAplicado));
    }

    private static string EscaparComodinesLike(string texto) => texto
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_")
        .Replace("[", "\\[");

    private async Task CompletarNombresAsync(List<HistorialRevisionFila> pagina, CancellationToken ct)
    {
        if (pagina.Count == 0)
            return;

        var idsEntidad = pagina.Select(f => f.IdBodega)
            .Concat(pagina.Where(f => f.Destino is not null).Select(f => f.Destino!.IdEntidad))
            .Distinct()
            .ToList();
        var entidades = await NombresConsulta.EntidadesAsync(db, idsEntidad, ct);

        var idsMotivo = pagina.Where(f => f.Motivo is not null).Select(f => (int)f.Motivo!.Valor).Distinct().ToList();
        var motivos = await NombresConsulta.MotivosAsync(db, idsMotivo, ct);

        var usuarios = await NombresConsulta.UsuariosAsync(db,
            pagina.SelectMany(f => new[] { f.IdUsuario, f.IdUsuarioEnvio, f.IdUsuarioRevision }).OfType<string>(), ct);

        var idsResponsable = pagina.Where(f => f.IdResponsable is not null).Select(f => f.IdResponsable!.Value).Distinct().ToList();
        var responsables = await NombresConsulta.ResponsablesAsync(db, idsResponsable, ct);

        foreach (var fila in pagina)
        {
            fila.Bodega = entidades.GetValueOrDefault(fila.IdBodega) ?? string.Empty;
            fila.DestinoNombre = fila.Destino is null ? null : entidades.GetValueOrDefault(fila.Destino.IdEntidad);
            fila.MotivoNombre = fila.Motivo is null
                ? null
                : motivos.GetValueOrDefault((int)fila.Motivo.Valor) ?? fila.Motivo.Nombre;
            fila.Usuario = NombresConsulta.NombreUsuario(usuarios, fila.IdUsuario);
            fila.UsuarioEnvio = fila.IdUsuarioEnvio is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioEnvio);
            fila.UsuarioRevision = fila.IdUsuarioRevision is null
                ? null
                : fila.AplicadoAutomatico ? NombresConsulta.NombreSistema : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioRevision);
            fila.ResponsableNombre = fila.IdResponsable is { } idResponsable ? responsables.GetValueOrDefault(idResponsable) : null;
        }
    }
}
