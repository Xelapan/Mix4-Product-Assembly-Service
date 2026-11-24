using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Common.Time;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Model;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Escribe en MIX3 los movimientos y el ensamble de aplicar un ensamble, con los modelos de escritura de
/// <c>Inv_Movimiento</c>, <c>Inv_MovimientoDetalle</c>, <c>Inv_Existencias</c> y <c>Pro_Ensamble</c>. Todo va por el mismo <see cref="EnsambleCafDbContext"/>, así que
/// comparte conexión y transacción con el <c>TransactionBehavior</c>.
/// </summary>
public sealed class MovimientosInventario(
    EnsambleCafDbContext db, ExistenciasConBloqueo existenciasConBloqueo, ConfiguracionEntidades entidades,
    IRelojGuatemala reloj)
    : IMovimientosInventario
{
    /// <summary>
    /// Revalida el destino al aplicar: distinto de la cafetería, existente, dado de alta y
    /// de un tipo permitido o listado entre las entidades de destino. El ensamble pudo cambiar de destino o el destino darse de baja desde que se eligió.
    /// </summary>
    public async Task ValidarDestinoAsync(int idDestino, int idCafeteria, CancellationToken ct)
    {
        if (idDestino == idCafeteria)
            throw new ReglaNegocioException("La bodega destino debe ser distinta de la cafetería de origen.");

        var esValido = await db.Entidades
            .AsNoTracking()
            .Where(entidades.DestinoPermitido())
            .AnyAsync(e => e.IdEntidad == idDestino, ct);

        if (!esValido)
            throw new ReglaNegocioException($"La bodega destino {idDestino} no es válida o no está permitida.");
    }

    public async Task<SentidoMovimiento> ObtenerSentidoMotivoAsync(int idMotivo, CancellationToken ct)
    {
        var factor = await db.TiposMovimiento
            .AsNoTracking()
            .Where(t => t.IdTipoMov == idMotivo && t.Debaja == null)
            .Select(t => (int?)t.Factor)
            .FirstOrDefaultAsync(ct);

        return factor switch
        {
            null => throw new ReglaNegocioException($"El motivo {idMotivo} no es válido o no está permitido."),
            < 0 => SentidoMovimiento.Salida,
            > 0 => SentidoMovimiento.Entrada,
            _ => throw new ReglaNegocioException($"El motivo {idMotivo} no tiene un factor de entrada o salida.")
        };
    }

    public async Task<int> RegistrarAsync(MovimientoDomain movimiento, CancellationToken ct)
    {
        // Cabecera: SaveChanges para obtener el identity que necesita el detalle.
        var cabecera = new Movimiento
        {
            Fecha = movimiento.Fecha,
            TotalCosto = movimiento.TotalCosto.Valor,
            TotalPrecio = movimiento.TotalPrecio.Valor,
            IdBodega = movimiento.IdBodega,
            IdEntidad = movimiento.IdEntidad,
            IdTipoMov = movimiento.IdTipoMov,
            Estado = movimiento.Estado,
            Observaciones = movimiento.Observaciones,
            IdUsuario = movimiento.IdUsuario,
            NoFactura = string.Empty,
            Serie = string.Empty,
            Iva = 0m,
            Isr = 0m,
            Reclasificado = movimiento.Reclasificado,
            IdArea = 0
        };
        db.MovimientosInventario.Add(cabecera);
        await db.SaveChangesAsync(ct);

        db.DetallesMovimiento.AddRange(movimiento.Renglones.Select(r => new MovimientoDetalle
        {
            IdMovInventario = cabecera.IdMovInventario,
            IdArticulo = r.IdArticulo,
            Cantidad = r.Cantidad.Valor,
            Precio = r.Precio.Valor,
            Costo = r.Costo.Valor
        }));

        await MoverExistenciasAsync(movimiento, cabecera.IdMovInventario, ct);
        await db.SaveChangesAsync(ct);

        return cabecera.IdMovInventario;
    }

    public async Task<int> RegistrarEnsambleAsync(int idIngreso, int idEgreso, CancellationToken ct)
    {
        var ensamble = new Ensamble { IdIngreso = idIngreso, IdEgreso = idEgreso };
        db.Ensambles.Add(ensamble);
        await db.SaveChangesAsync(ct);
        return ensamble.IdEnsamble;
    }

    // Bloquea las existencias de la bodega antes de modificarlas; el delta es negativo en una salida.
    private async Task MoverExistenciasAsync(MovimientoDomain movimiento, int idMovInventario, CancellationToken ct)
    {
        var renglones = movimiento.Renglones.OrderBy(r => r.IdArticulo).ToList();
        var saldos = await existenciasConBloqueo.ObtenerAsync(
            movimiento.IdBodega, renglones.Select(r => r.IdArticulo).ToList(), ct);

        foreach (var renglon in renglones)
        {
            var delta = movimiento.Sentido == SentidoMovimiento.Salida
                ? Cantidad.Cero - renglon.Cantidad
                : renglon.Cantidad;

            var existe = saldos.TryGetValue(renglon.IdArticulo, out var saldo);
            var nuevo = ((existe ? saldo : Cantidad.Cero) + delta).Valor;

            if (existe)
            {
                var idBodega = movimiento.IdBodega;
                var idArticulo = renglon.IdArticulo;
                await db.Existencias
                    .Where(e => e.IdEntidad == idBodega && e.IdArticulo == idArticulo)
                    .ExecuteUpdateAsync(s => s.SetProperty(e => e.Cantidad, nuevo), ct);
            }
            else
            {
                db.Existencias.Add(new Existencia
                {
                    IdEntidad = movimiento.IdBodega,
                    IdArticulo = renglon.IdArticulo,
                    Cantidad = nuevo
                });
            }

            if (nuevo < 0)
            {
                db.BitacoraExistenciasNegativas.Add(new BitacoraExistenciaNegativa
                {
                    IdMovInventario = idMovInventario,
                    IdArticulo = renglon.IdArticulo,
                    IdEntidad = movimiento.IdBodega,
                    Cantidad = nuevo,
                    FechaOperacion = reloj.Ahora()
                });
            }
        }
    }
}
