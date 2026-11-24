using System.Text.Json.Serialization;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Model;
using mix4_product_assembly_service.Domain.Puertos;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.ValidarEnsamblePos;

/// <summary>Un movimiento escrito: su número, tipo, número de líneas y totales a 5 decimales.</summary>
public sealed record MovimientoAplicadoDto(int IdMovInventario, int Tipo, int Lineas, decimal TotalCosto, decimal TotalPrecio)
{
    public static MovimientoAplicadoDto Desde(int idMovInventario, MovimientoDomain movimiento) => new(
        idMovInventario, movimiento.IdTipoMov, movimiento.Renglones.Count,
        movimiento.TotalCosto.Valor, movimiento.TotalPrecio.Valor);
}

/// <summary>Respuesta de validar el ensamble, que queda aplicado; mapeo manual.</summary>
public sealed record ValidarEnsamblePosDto(
    int IdEnsamblePos,
    string Estado,
    DateTime FechaAplicado,
    int IdEnsamble,
    MovimientoAplicadoDto Egreso,
    MovimientoAplicadoDto Ingreso,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MovimientoAplicadoDto? Recepcion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MovimientoAplicadoDto? Entrega,
    MovimientoAplicadoDto MovimientoMotivo,
    Responsable Responsable)
{
    public static ValidarEnsamblePosDto Desde(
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
        responsable);
}
