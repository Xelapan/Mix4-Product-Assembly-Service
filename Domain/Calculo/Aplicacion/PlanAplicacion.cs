using mix4_product_assembly_service.Domain.Comun;
using EnsamblePos = mix4_product_assembly_service.Domain.EnsamblePos.EnsamblePos;
using mix4_product_assembly_service.Domain.Model;

namespace mix4_product_assembly_service.Domain.Calculo.Aplicacion;

/// <summary>Los cinco movimientos de una aplicación, listos para escribir.</summary>
public sealed record MovimientosPlaneados(
    MovimientoDomain Egreso, MovimientoDomain Ingreso, MovimientoDomain Recepcion, MovimientoDomain Entrega, MovimientoDomain Motivo,
    MovimientoDomain? TrasladoEgreso = null, MovimientoDomain? TrasladoIngreso = null);

/// <summary>
/// Arma los cinco movimientos de aplicar un ensamble a partir de su cálculo. Puro: no lee ni escribe nada.
/// </summary>
public static class PlanAplicacion
{
    /// <summary>
    /// Egreso con las materias primas unidas por artículo (normal + gasto suman una sola línea, con el mismo costo y
    /// precio de catálogo); ingreso (22), recepción (50) en el destino y entrega (51) en la cafetería con los ítems
    /// (costo formulado o de catálogo y precio de catálogo). El quinto movimiento es el del motivo: en el destino y con
    /// las mismas líneas y observación que la recepción; su sentido lo resuelve quien llama a partir del factor del tipo
    /// de movimiento. La observación es «Ensamble {n} · {observación final}» o «Ensamble {n}» si el motivo no tiene
    /// nombre ni hay texto; con responsable va entre el motivo y el texto.
    /// </summary>
    /// <exception cref="ReglaNegocioException">El ensamble no tiene bodega destino o motivo.</exception>
    public static MovimientosPlaneados Armar(
        mix4_product_assembly_service.Domain.EnsamblePos.EnsamblePos ensamblePos, ResultadoCalculo calculo, TipoOperacion tipos, Guid idUsuario, DateTime fecha,
        SentidoMovimiento sentidoMotivo, string? nombreResponsable = null)
    {
        var destino = ensamblePos.Destino
            ?? throw new ReglaNegocioException("Debe elegir la bodega destino para aplicar.");
        var motivo = ensamblePos.Motivo
            ?? throw new ReglaNegocioException("Debe elegir el motivo para aplicar.");

        var idBodega = ensamblePos.IdBodega;
        var observacion = Observacion(ensamblePos, nombreResponsable);

        var egreso = MovimientoDomain.EnsambleEgreso(fecha, idBodega, observacion, idUsuario, tipos.EnsambleEgreso);
        foreach (var materia in calculo.MateriasPrimas.GroupBy(m => m.Clave.IdArticulo))
        {
            var primera = materia.First();
            var cantidad = materia.Aggregate(Cantidad.Cero, (suma, m) => suma + m.Cantidad);
            egreso.IncluirRenglon(materia.Key, cantidad, primera.Precio, primera.Costo);
        }

        var ingreso = MovimientoDomain.EnsambleIngreso(fecha, idBodega, observacion, idUsuario, tipos.EnsambleIngreso);
        var recepcion = MovimientoDomain.RecepcionProducto(fecha, destino.IdEntidad, idBodega, observacion, idUsuario, tipos.RecepcionProducto);
        var entrega = MovimientoDomain.EntregaProducto(fecha, idBodega, destino.IdEntidad, observacion, idUsuario, tipos.EntregaProducto);
        var movimientoMotivo = MovimientoDomain.MovimientoMotivo(fecha, destino.IdEntidad, observacion, idUsuario, motivo.Id, sentidoMotivo);
        foreach (var item in calculo.Items)
        {
            ingreso.IncluirRenglon(item.IdArticulo, item.Cantidad, item.Precio, item.CostoUnitario);
            recepcion.IncluirRenglon(item.IdArticulo, item.Cantidad, item.Precio, item.CostoUnitario);
            entrega.IncluirRenglon(item.IdArticulo, item.Cantidad, item.Precio, item.CostoUnitario);
            movimientoMotivo.IncluirRenglon(item.IdArticulo, item.Cantidad, item.Precio, item.CostoUnitario);
        }

        MovimientoDomain? trasladoEgreso = null;
        MovimientoDomain? trasladoIngreso = null;
        if (calculo.IdPanaderiaHermana is { } idPanaderia && calculo.Traslados.Count > 0)
        {
            trasladoEgreso = MovimientoDomain.TrasladoEgreso(fecha, idPanaderia, idBodega, observacion, idUsuario, tipos.TrasladoEgreso);
            trasladoIngreso = MovimientoDomain.TrasladoIngreso(fecha, idBodega, idPanaderia, observacion, idUsuario, tipos.TrasladoIngreso);
            foreach (var traslado in calculo.Traslados)
            {
                trasladoEgreso.IncluirRenglon(traslado.IdArticulo, traslado.Cantidad, traslado.Precio, traslado.Costo);
                trasladoIngreso.IncluirRenglon(traslado.IdArticulo, traslado.Cantidad, traslado.Precio, traslado.Costo);
            }
        }

        return new MovimientosPlaneados(egreso, ingreso, recepcion, entrega, movimientoMotivo, trasladoEgreso, trasladoIngreso);
    }

    /// <summary>
    /// Motivo, responsable y texto del usuario, en ese orden y separados por « - ». El responsable va por nombre: el código de empleado nunca
    /// se escribe en los movimientos.
    /// </summary>
    private static string Observacion(
        mix4_product_assembly_service.Domain.EnsamblePos.EnsamblePos ensamblePos, string? nombreResponsable)
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(ensamblePos.Motivo?.Nombre)) partes.Add(ensamblePos.Motivo!.Nombre.Trim());
        if (!string.IsNullOrWhiteSpace(nombreResponsable)) partes.Add($"Responsable: {nombreResponsable.Trim()}");
        if (!string.IsNullOrWhiteSpace(ensamblePos.Observacion?.Texto)) partes.Add(ensamblePos.Observacion!.Texto!.Trim());

        return partes.Count == 0
            ? $"Ensamble {ensamblePos.IdEnsamblePos}"
            : $"Ensamble {ensamblePos.IdEnsamblePos} · {string.Join(" - ", partes)}";
    }
}
