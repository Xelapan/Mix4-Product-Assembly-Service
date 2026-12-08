using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

/// <summary>
/// Detalle del ensamble, solo lectura: una fila <c>AsNoTracking</c> con el encabezado, los renglones y
/// sus opciones; después, una consulta por tabla de nombres (artículos, entidades, motivos, usuarios de
/// Mix3) y el DTO se arma en memoria con <see cref="IMapper"/>. No instancia el agregado ni guarda cambios.
/// </summary>
public class ObtenerDetalleHandler(
    EnsambleCafDbContext db,
    IAutorizacionCafeteria autorizacion,
    IMapper mapper) : IRequestHandler<ObtenerDetalleQuery, DetalleEnsamblePosDto>
{
    public async Task<DetalleEnsamblePosDto> Handle(ObtenerDetalleQuery request, CancellationToken ct)
    {
        var idEnsamblePos = request.IdEnsamblePos;

        if (request.ParaHistorialRevision)
            await autorizacion.ValidarEnsamblePosParaHistorialRevisionAsync(idEnsamblePos, ct);
        else
            await autorizacion.ValidarEnsamblePosParaLecturaAsync(idEnsamblePos, ct);

        var fila = await db.EnsamblesPos
            .AsNoTracking()
            .Where(d => d.IdEnsamblePos == idEnsamblePos)
            .Select(d => new DetalleEnsamblePosFila
            {
                IdEnsamblePos = d.IdEnsamblePos,
                IdBodega = d.IdBodega,
                Fecha = d.Fecha,
                IdUsuario = d.IdUsuario,
                IdUsuarioMix4 = d.IdUsuarioMix4,
                Estado = d.Estado,
                Motivo = d.Motivo,
                Destino = d.Destino,
                Observacion = d.Observacion,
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
                IdEnsamble = d.IdEnsamble,
                FechaAplicado = d.FechaAplicado,
                IdUsuarioEnvio = d.IdUsuarioEnvio,
                FechaEnvio = d.FechaEnvio,
                IdUsuarioAplico = d.IdUsuarioAplico,
                IdUsuarioCompletado = d.IdUsuarioCompletado,
                FechaCompletado = d.FechaCompletado,
                EstadoRevision = d.EstadoRevision,
                TipoMotivoRevision = d.TipoMotivoRevision,
                IdUsuarioRevision = d.IdUsuarioRevision,
                FechaRevision = d.FechaRevision,
                MotivoRechazo = d.MotivoRechazo,
                AplicadoAutomatico = d.AplicadoAutomatico,
                FechaProximoIntento = d.FechaProximoIntento,
                Renglones = d.Renglones
                    .OrderBy(r => r.IdRenglon)
                    .Select(r => new RenglonDetalleFila
                    {
                        IdRenglon = r.IdRenglon,
                        IdPlatillo = r.IdPlatillo,
                        Cantidad = r.Cantidad,
                        Opciones = r.Opciones
                            .Select(o => new OpcionDetalleFila { IdOpcionTipo = o.IdOpcionTipo, IdArticulo = o.IdArticulo })
                            .ToList()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NoEncontradoException($"El ensamble {idEnsamblePos} no fue encontrado.");

        await CompletarNombresAsync(fila, ct);
        await CompletarCostosAsync(fila, ct);

        return mapper.Map<DetalleEnsamblePosDto>(fila);
    }

    /// <summary>
    /// Costo por renglón con el costo unitario de las líneas del ingreso (una sola consulta para todos los artículos). Un
    /// ensamble sin ingreso, o con algún artículo sin línea, deja el costo en null en lugar de un 0 que parecería real.
    /// </summary>
    private async Task CompletarCostosAsync(DetalleEnsamblePosFila fila, CancellationToken ct)
    {
        if (fila.IdIngreso is not { } idIngreso) return;

        var idsArticulo = fila.Renglones
            .SelectMany(r => r.Opciones.Select(o => o.IdArticulo).Append(r.IdPlatillo))
            .Distinct()
            .ToList();

        var lineas = await db.DetallesMovimiento
            .AsNoTracking()
            .Where(d => d.IdMovInventario == idIngreso && idsArticulo.Contains(d.IdArticulo))
            .Select(d => new { d.IdArticulo, d.Costo })
            .ToListAsync(ct);
        // Sin clave que distinga líneas repetidas del artículo, el menor costo es el desempate estable.
        lineas = [.. lineas.OrderBy(l => l.IdArticulo).ThenBy(l => l.Costo)];
        var costoUnitario = lineas.GroupBy(l => l.IdArticulo).ToDictionary(g => g.Key, g => new Monto(g.First().Costo));

        foreach (var renglon in fila.Renglones)
        {
            var articulos = renglon.Opciones.Select(o => o.IdArticulo).Append(renglon.IdPlatillo).ToList();
            if (articulos.Any(a => !costoUnitario.ContainsKey(a))) continue;

            renglon.Costo = articulos.Aggregate(Monto.Cero, (total, a) => total + Monto.De(renglon.Cantidad, costoUnitario[a]));
        }
    }

    private async Task CompletarNombresAsync(DetalleEnsamblePosFila fila, CancellationToken ct)
    {
        var idsArticulo = fila.Renglones
            .Select(r => r.IdPlatillo)
            .Concat(fila.Renglones.SelectMany(r => r.Opciones).Select(o => o.IdArticulo))
            .Distinct()
            .ToList();
        var articulos = await NombresConsulta.ArticulosAsync(db, idsArticulo, ct);

        List<int> idsEntidad = fila.Destino is null ? [fila.IdBodega] : [fila.IdBodega, fila.Destino.IdEntidad];
        var entidades = await NombresConsulta.EntidadesAsync(db, idsEntidad, ct);

        List<int> idsMotivo = fila.Motivo is null ? [] : [(int)fila.Motivo.Valor];
        var motivos = await NombresConsulta.MotivosAsync(db, idsMotivo, ct);

        var usuarios = await NombresConsulta.UsuariosAsync(
            db, new[] { fila.IdUsuario, fila.IdUsuarioEnvio, fila.IdUsuarioAplico, fila.IdUsuarioCompletado, fila.IdUsuarioRevision }.OfType<string>(), ct);

        List<int> idsResponsable = fila.IdResponsable is { } id ? [id] : [];
        var responsables = await NombresConsulta.ResponsablesAsync(db, idsResponsable, ct);

        // Una llamada a Pos_BusquedaOpcion por platillo distinto (no por renglón).
        var tiposOpcion = await NombresConsulta.TiposOpcionAsync(
            db, [.. fila.Renglones.Select(r => r.IdPlatillo).Distinct()], ct);

        fila.Bodega = entidades.GetValueOrDefault(fila.IdBodega) ?? string.Empty;
        fila.DestinoNombre = fila.Destino is null ? null : entidades.GetValueOrDefault(fila.Destino.IdEntidad);
        fila.MotivoNombre = fila.Motivo is null
            ? null
            : motivos.GetValueOrDefault((int)fila.Motivo.Valor) ?? fila.Motivo.Nombre;
        fila.Usuario = NombresConsulta.NombreUsuario(usuarios, fila.IdUsuario);
        fila.UsuarioEnvio = fila.IdUsuarioEnvio is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioEnvio);
        fila.UsuarioAplico = fila.IdUsuarioAplico is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioAplico);
        fila.UsuarioCompletado = fila.IdUsuarioCompletado is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioCompletado);
        fila.UsuarioRevision = fila.IdUsuarioRevision is null ? null : NombresConsulta.NombreUsuario(usuarios, fila.IdUsuarioRevision);
        fila.ResponsableNombre = fila.IdResponsable is { } idResponsable ? responsables.GetValueOrDefault(idResponsable) : null;

        foreach (var renglon in fila.Renglones)
        {
            renglon.Platillo = articulos.GetValueOrDefault(renglon.IdPlatillo) ?? string.Empty;
            var tiposDelPlatillo = tiposOpcion.GetValueOrDefault(renglon.IdPlatillo);
            foreach (var opcion in renglon.Opciones)
            {
                opcion.Articulo = articulos.GetValueOrDefault(opcion.IdArticulo) ?? string.Empty;

                // Sin nombre (platillo sin alias o tipo ausente en el procedimiento) se muestra el id del tipo.
                string? nombreTipo = null;
                tiposDelPlatillo?.TryGetValue(NombresConsulta.ClaveTipoOpcion(opcion.IdOpcionTipo), out nombreTipo);
                opcion.OpcionTipo = string.IsNullOrWhiteSpace(nombreTipo) ? opcion.IdOpcionTipo : nombreTipo;
            }
        }
    }
}
