namespace mix4_product_assembly_service.Domain.Calculo.Aplicacion;

/// <summary>Números de los movimientos que escribió la aplicación del ensamble.</summary>
public sealed record MovimientosAplicados(
    int IdEgreso, int IdIngreso, int IdEnsamble, int IdRecepcion, int IdEntrega, int IdMovimientoMotivo,
    int? IdTrasladoEgreso = null, int? IdTrasladoIngreso = null);
