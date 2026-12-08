using System.Text.Json.Serialization;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Model;
using mix4_product_assembly_service.Domain.Puertos;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AplicarEnsamblePos;

public sealed record MovimientoAplicadoDto(int IdMovInventario, int Tipo, int Lineas, decimal TotalCosto, decimal TotalPrecio)
{
    public static MovimientoAplicadoDto Desde(int idMovInventario, MovimientoDomain movimiento) => new(
        idMovInventario, movimiento.IdTipoMov, movimiento.Renglones.Count,
        movimiento.TotalCosto.Valor, movimiento.TotalPrecio.Valor);
}

public sealed record AplicarEnsamblePosDto(
    int IdEnsamblePos,
    string Estado,
    DateTime FechaAplicado,
    int IdEnsamble,
    MovimientoAplicadoDto Egreso,
    MovimientoAplicadoDto Ingreso,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MovimientoAplicadoDto? Recepcion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MovimientoAplicadoDto? Entrega,
    MovimientoAplicadoDto MovimientoMotivo,
    Responsable Responsable,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MovimientoAplicadoDto? TrasladoEgreso = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MovimientoAplicadoDto? TrasladoIngreso = null)
{
    public static AplicarEnsamblePosDto Desde(
        EnsamblePos ensamblePos, MovimientosPlaneados plan, MovimientosAplicados ids, Responsable responsable) => new(
        ensamblePos.IdEnsamblePos,
        ensamblePos.Estado.ToString(),
        ensamblePos.FechaAplicado!.Value,
        ids.IdEnsamble,
        MovimientoAplicadoDto.Desde(ids.IdEgreso, plan.Egreso),
        MovimientoAplicadoDto.Desde(ids.IdIngreso, plan.Ingreso),
        MovimientoAplicadoDto.Desde(ids.IdRecepcion, plan.Recepcion),
        MovimientoAplicadoDto.Desde(ids.IdEntrega, plan.Entrega),
        MovimientoAplicadoDto.Desde(ids.IdMovimientoMotivo, plan.Motivo),
        responsable,
        ids.IdTrasladoEgreso is { } idTe && plan.TrasladoEgreso is not null ? MovimientoAplicadoDto.Desde(idTe, plan.TrasladoEgreso) : null,
        ids.IdTrasladoIngreso is { } idTi && plan.TrasladoIngreso is not null ? MovimientoAplicadoDto.Desde(idTi, plan.TrasladoIngreso) : null);
}
