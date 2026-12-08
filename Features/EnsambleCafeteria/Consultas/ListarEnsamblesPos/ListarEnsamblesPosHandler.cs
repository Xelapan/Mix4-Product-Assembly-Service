using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarEnsamblesPos;

/// <summary>
/// Listado de ensambles, solo lectura: LINQ con <c>AsNoTracking</c>, sin instanciar el agregado ni
/// guardar cambios. Los filtros de destino y motivo comparan el objeto de valor completo con una constante,
/// que EF traduce al <c>WHERE</c>. Después de paginar, una consulta por página resuelve los nombres (bodegas y destinos,
/// motivos, usuarios de Mix3) y el DTO se arma en memoria con <see cref="IMapper"/>.
/// </summary>
public class ListarEnsamblesPosHandler(
    EnsambleCafDbContext db,
    IAutorizacionCafeteria autorizacion,
    IMapper mapper) : IRequestHandler<ListarEnsamblesPosQuery, ListadoEnsamblesPosDto>
{
    public async Task<ListadoEnsamblesPosDto> Handle(ListarEnsamblesPosQuery request, CancellationToken ct)
    {
        var bodegas = (await BodegasConsulta.ResolverAsync(request.Bodegas, autorizacion, ct)).ToList();

        var vacia = new ListadoEnsamblesPosDto(request.Pagina, request.Tamano, 0, [], ResumenListadoDto.Vacio);
        if (bodegas.Count == 0)
            return vacia;

        // Rango inclusivo: fecha >= inicio && fecha < fin + 1 día. Con FechaAplicado nula (borrador) la comparación
        // es falsa, así que los borradores quedan fuera sin filtro adicional.
        var inicio = request.FechaInicio!.Value.ToDateTime(TimeOnly.MinValue);
        var finExclusivo = request.FechaFin!.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var porAplicacion = request.PorAplicacion;

        var ensamblesPos = db.EnsamblesPos
            .AsNoTracking()
            .Where(d => bodegas.Contains(d.IdBodega));
        ensamblesPos = porAplicacion
            ? ensamblesPos.Where(d => d.FechaAplicado >= inicio && d.FechaAplicado < finExclusivo)
            : ensamblesPos.Where(d => d.Fecha >= inicio && d.Fecha < finExclusivo);

        if (!string.IsNullOrEmpty(request.Estado))
        {
            var estado = Enum.Parse<EstadoEnsamblePos>(request.Estado, ignoreCase: true);
            ensamblesPos = ensamblesPos.Where(d => d.Estado == estado);
        }

        if (!string.IsNullOrEmpty(request.EstadoRevision))
        {
            var estadoRev = Enum.Parse<EstadoRevision>(request.EstadoRevision, ignoreCase: true);
            ensamblesPos = ensamblesPos.Where(d =>
                (d.Estado == EstadoEnsamblePos.Aplicado || d.Estado == EstadoEnsamblePos.Completado)
                && d.EstadoRevision == estadoRev);
        }

        if (request.IdEnsamblePos is { } idEnsamblePos)
            ensamblesPos = ensamblesPos.Where(d => d.IdEnsamblePos == idEnsamblePos);

        if (!string.IsNullOrEmpty(request.IdUsuarioMix3))
        {
            var idUsuario = Guid.Parse(request.IdUsuarioMix3).ToString("D").ToLowerInvariant();
            ensamblesPos = ensamblesPos.Where(d => d.IdUsuario == idUsuario);
        }

        if (request.IdUsuarioMix4 is { } idUsuarioMix4)
            ensamblesPos = ensamblesPos.Where(d => d.IdUsuarioMix4 == idUsuarioMix4);

        if (request.IdMotivo is { } idMotivo)
        {
            Motivo motivo;
            try { motivo = Motivo.De(idMotivo); }
            catch (ReglaNegocioException) { return vacia; }
            ensamblesPos = ensamblesPos.Where(d => d.Motivo == motivo);
        }

        if (request.IdDestino is { } idDestino)
        {
            var destino = new BodegaDestino(idDestino);
            ensamblesPos = ensamblesPos.Where(d => d.Destino == destino);
        }

        if (request.IdMovimiento is { } idMovimiento)
            ensamblesPos = ensamblesPos.Where(d =>
                d.IdEgreso == idMovimiento || d.IdIngreso == idMovimiento
                || d.IdRecepcion == idMovimiento || d.IdEntrega == idMovimiento
                || d.IdMovimientoMotivo == idMovimiento
                || d.IdTrasladoEgreso == idMovimiento || d.IdTrasladoIngreso == idMovimiento);

        if (!string.IsNullOrWhiteSpace(request.Usuario))
        {
            var patron = $"%{EscaparComodinesLike(request.Usuario.Trim())}%";
            ensamblesPos = ensamblesPos.Where(d => db.UsuariosMix3.Any(u =>
                u.UserId.ToString().ToLower() == d.IdUsuario && EF.Functions.Like(u.UserName, patron, "\\")));
        }

        if (!string.IsNullOrWhiteSpace(request.Responsable))
        {
            var patron = $"%{EscaparComodinesLike(request.Responsable.Trim())}%";
            ensamblesPos = ensamblesPos.Where(d => db.Entidades.Any(e =>
                e.IdEntidad == d.IdResponsable && EF.Functions.Like(e.Nombre!, patron, "\\")));
        }

        var filas = ensamblesPos.Select(d => new EnsamblePosListadoFila
        {
            IdEnsamblePos = d.IdEnsamblePos,
            IdBodega = d.IdBodega,
            Fecha = d.Fecha,
            FechaAplicado = d.FechaAplicado,
            IdUsuario = d.IdUsuario,
            IdUsuarioMix4 = d.IdUsuarioMix4,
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
            IdTrasladoEgreso = d.IdTrasladoEgreso,
            IdTrasladoIngreso = d.IdTrasladoIngreso,
            IdResponsable = d.IdResponsable,
            EstadoRevision = d.EstadoRevision,
            TipoMotivoRevision = d.TipoMotivoRevision,
            MotivoRechazo = d.MotivoRechazo,
            IdUsuarioRevision = d.IdUsuarioRevision,
            FechaRevision = d.FechaRevision,
            IdUsuarioAplico = d.IdUsuarioAplico,
            FechaCompletado = d.FechaCompletado,
            IdUsuarioCompletado = d.IdUsuarioCompletado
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
        var pagina = campo is "bodega" or "usuario" or "responsable" or "motivo" or "destino"
            ? await PaginaOrdenadaPorNombreAsync(filas, campo, request, ct)
            : await Ordenar(filas, campo, request.Descendente, porAplicacion)
                .Skip((request.Pagina - 1) * request.Tamano)
                .Take(request.Tamano)
                .ToListAsync(ct);

        await CompletarNombresAsync(pagina, ct);

        var elementos = pagina.Select(mapper.Map<EnsamblePosListadoDto>).ToList();
        return new ListadoEnsamblesPosDto(request.Pagina, request.Tamano, total, elementos, resumen);
    }

    /// <summary>Orden en SQL por columnas propias; sin <paramref name="campo"/> conserva el orden por fecha descendente. Los nulos van al final.</summary>
    private static IOrderedQueryable<EnsamblePosListadoFila> Ordenar(
        IQueryable<EnsamblePosListadoFila> filas, string? campo, bool desc, bool porAplicacion)
    {
        IOrderedQueryable<EnsamblePosListadoFila> o = campo switch
        {
            null => porAplicacion
                ? filas.OrderByDescending(f => f.FechaAplicado)
                : filas.OrderByDescending(f => f.Fecha),
            "idensamblepos" => desc ? filas.OrderByDescending(f => f.IdEnsamblePos) : filas.OrderBy(f => f.IdEnsamblePos),
            "fecha" => desc ? filas.OrderByDescending(f => f.Fecha) : filas.OrderBy(f => f.Fecha),
            "fechaaplicado" => desc
                ? filas.OrderBy(f => f.FechaAplicado == null).ThenByDescending(f => f.FechaAplicado)
                : filas.OrderBy(f => f.FechaAplicado == null).ThenBy(f => f.FechaAplicado),
            "renglones" => desc ? filas.OrderByDescending(f => f.Renglones) : filas.OrderBy(f => f.Renglones),
            "costo" => desc
                ? filas.OrderBy(f => f.Costo == null).ThenByDescending(f => f.Costo)
                : filas.OrderBy(f => f.Costo == null).ThenBy(f => f.Costo),
            _ => desc ? filas.OrderByDescending(f => f.Estado) : filas.OrderBy(f => f.Estado)
        };
        return o.ThenByDescending(f => f.IdEnsamblePos);
    }

    /// <summary>
    /// Ordena por el texto que ve el usuario (bodega, destino, motivo, usuario, responsable). Esos nombres viven en tablas de MIX3
    /// y se resuelven con los mismos diccionarios del listado: se leen solo las claves de todo el filtro, se ordenan en memoria y
    /// se trae la fila completa únicamente de la página pedida. Los nulos quedan al final.
    /// </summary>
    private async Task<List<EnsamblePosListadoFila>> PaginaOrdenadaPorNombreAsync(
        IQueryable<EnsamblePosListadoFila> filas, string campo, ListarEnsamblesPosQuery request, CancellationToken ct)
    {
        var claves = await filas
            .Select(f => new { f.IdEnsamblePos, f.IdBodega, f.IdUsuario, f.IdResponsable, f.Motivo, f.Destino })
            .ToListAsync(ct);

        var idsEntidad = claves.Select(c => c.IdBodega)
            .Concat(claves.Where(c => c.Destino is not null).Select(c => c.Destino!.IdEntidad))
            .Distinct().ToList();
        var entidades = campo is "bodega" or "destino" ? await NombresConsulta.EntidadesAsync(db, idsEntidad, ct) : [];
        var motivos = campo == "motivo"
            ? await NombresConsulta.MotivosAsync(db,
                claves.Where(c => c.Motivo is not null).Select(c => (int)c.Motivo!.Valor).Distinct().ToList(), ct)
            : [];
        var usuarios = campo == "usuario" ? await NombresConsulta.UsuariosAsync(db, claves.Select(c => c.IdUsuario), ct) : [];
        var responsables = campo == "responsable"
            ? await NombresConsulta.ResponsablesAsync(db,
                claves.Where(c => c.IdResponsable is not null).Select(c => c.IdResponsable!.Value).Distinct().ToList(), ct)
            : [];

        string? Texto(int idBodega, string idUsuario, int? idResponsable, Motivo? motivo, BodegaDestino? destino) => campo switch
        {
            "bodega" => entidades.GetValueOrDefault(idBodega) ?? string.Empty,
            "destino" => destino is null ? null : entidades.GetValueOrDefault(destino.IdEntidad),
            "motivo" => motivo is null ? null : motivos.GetValueOrDefault((int)motivo.Valor) ?? motivo.Nombre,
            "usuario" => NombresConsulta.NombreUsuario(usuarios, idUsuario),
            _ => idResponsable is { } r ? responsables.GetValueOrDefault(r) : null
        };

        var conTexto = claves
            .Select(c => (c.IdEnsamblePos, Texto: Texto(c.IdBodega, c.IdUsuario, c.IdResponsable, c.Motivo, c.Destino)))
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

    /// <summary>
    /// Borradores, aplicados y costo aplicado de todo el filtro, con una sola consulta agregada por estado en lugar de
    /// recorrer las páginas.
    /// </summary>
    private static async Task<ResumenListadoDto> ResumirAsync(IQueryable<EnsamblePosListadoFila> filas, CancellationToken ct)
    {
        var grupos = await filas
            .GroupBy(f => f.Estado)
            .Select(g => new
            {
                Estado = g.Key,
                Total = g.Count(),
                Costo = g.Sum(f => f.Costo ?? 0m)
            })
            .ToListAsync(ct);

        var aplicados = grupos.FirstOrDefault(g => g.Estado == EstadoEnsamblePos.Aplicado);
        return new ResumenListadoDto(
            TotalBorradores: grupos.FirstOrDefault(g => g.Estado == EstadoEnsamblePos.Borrador)?.Total ?? 0,
            TotalAplicados: aplicados?.Total ?? 0,
            CostoAplicado: Redondeo.A5(aplicados?.Costo ?? 0m),
            TotalCompletados: grupos.FirstOrDefault(g => g.Estado == EstadoEnsamblePos.Completado)?.Total ?? 0);
    }

    /// <summary>Hace literales los comodines de LIKE del texto buscado, con <c>\</c> como carácter de escape.</summary>
    private static string EscaparComodinesLike(string texto) => texto
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_")
        .Replace("[", "\\[");

    /// <summary>Una consulta por página a <c>Entidades</c>, <c>TiposMovimiento</c> y <c>UsuariosMix3</c>.</summary>
    private async Task CompletarNombresAsync(List<EnsamblePosListadoFila> pagina, CancellationToken ct)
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
            pagina.SelectMany(f => new[] { f.IdUsuario, f.IdUsuarioRevision, f.IdUsuarioAplico, f.IdUsuarioCompletado }).OfType<string>(), ct);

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
            fila.UsuarioRevision = fila.IdUsuarioRevision is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioRevision);
            fila.UsuarioAplico = fila.IdUsuarioAplico is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioAplico);
            fila.UsuarioCompletado = fila.IdUsuarioCompletado is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioCompletado);
            fila.ResponsableNombre = fila.IdResponsable is { } idResponsable ? responsables.GetValueOrDefault(idResponsable) : null;
        }
    }
}
