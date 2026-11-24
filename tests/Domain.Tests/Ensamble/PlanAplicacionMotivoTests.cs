using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Model;
using Shouldly;

namespace Domain.Tests.Ensamble;

/// <summary>Quinto movimiento del plan: el del motivo, con las líneas de la recepción, en el destino.</summary>
public class PlanAplicacionMotivoTests
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime FechaAplicacion = new(2026, 10, 27, 12, 30, 0);
    private static readonly Guid Usuario = Guid.Parse("a1111111-1111-1111-1111-111111111111");
    private static readonly TipoOperacion Tipos = new()
        { EnsambleEgreso = 23, EnsambleIngreso = 22, RecepcionProducto = 50, EntregaProducto = 51 };

    private static readonly ResultadoCalculo Calculo1052 = CalculadoraEnsamble.Calcular(Esperanza,
        EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

    private static EnsamblePos Crear(int idMotivo = 43, string? texto = "Almuerzo personal turno mañana")
    {
        var doc = EnsamblePos.Crear(Esperanza, "87101adf-e0c5-485c-be10-6255c1baac75", new DateTime(2026, 10, 26, 12, 40, 0));
        doc.IdEnsamblePos = 1052;
        doc.CambiarEncabezado(Motivo.De(idMotivo), texto, new BodegaDestino(Gth));
        return doc;
    }

    private static MovimientosPlaneados Armar(EnsamblePos doc, SentidoMovimiento sentido = SentidoMovimiento.Salida) =>
        PlanAplicacion.Armar(doc, Calculo1052, Tipos, Usuario, FechaAplicacion, sentido);

    private static (int, decimal, decimal, decimal) Firma(DetalleMovimientoDomain r) =>
        (r.IdArticulo, r.Cantidad.Valor, r.Precio.Valor, r.Costo.Valor);

    [Fact]
    public void El_quinto_movimiento_es_del_tipo_del_motivo_en_el_destino()
    {
        var motivo = Armar(Crear(43)).Motivo;

        motivo.IdTipoMov.ShouldBe(43);
        motivo.IdBodega.ShouldBe(Gth);
        motivo.IdEntidad.ShouldBe(Gth);
        motivo.Sentido.ShouldBe(SentidoMovimiento.Salida);
    }

    [Fact]
    public void El_sentido_del_motivo_es_el_recibido()
    {
        Armar(Crear(), SentidoMovimiento.Entrada).Motivo.Sentido.ShouldBe(SentidoMovimiento.Entrada);
    }

    [Fact]
    public void Lleva_las_mismas_lineas_cantidades_costos_y_precios_que_la_recepcion()
    {
        var plan = Armar(Crear());

        plan.Motivo.Renglones.Count.ShouldBe(10);
        plan.Motivo.Renglones.Select(Firma).ShouldBe(plan.Recepcion.Renglones.Select(Firma));
    }

    [Fact]
    public void Los_totales_coinciden_con_los_de_la_recepcion()
    {
        var plan = Armar(Crear());

        plan.Motivo.TotalCosto.Valor.ShouldBe(90.27024m);
        plan.Motivo.TotalPrecio.Valor.ShouldBe(418.00000m);
        plan.Motivo.TotalCosto.ShouldBe(plan.Recepcion.TotalCosto);
        plan.Motivo.TotalPrecio.ShouldBe(plan.Recepcion.TotalPrecio);
    }

    [Fact]
    public void Lleva_la_observacion_de_la_recepcion_el_usuario_y_la_fecha()
    {
        var plan = Armar(Crear());

        plan.Motivo.Observaciones.ShouldBe(plan.Recepcion.Observaciones);
        plan.Motivo.Observaciones.ShouldBe("Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana");
        plan.Motivo.IdUsuario.ShouldBe(Usuario);
        plan.Motivo.Fecha.ShouldBe(FechaAplicacion);
    }

    [Fact]
    public void Los_otros_cuatro_movimientos_no_cambian()
    {
        var plan = Armar(Crear());

        plan.Egreso.IdTipoMov.ShouldBe(23);
        plan.Egreso.Renglones.Count.ShouldBe(14);
        plan.Egreso.TotalCosto.Valor.ShouldBe(90.27025m);
        plan.Ingreso.IdTipoMov.ShouldBe(22);
        plan.Ingreso.TotalCosto.Valor.ShouldBe(90.27024m);
        plan.Recepcion.IdTipoMov.ShouldBe(50);
        plan.Recepcion.IdBodega.ShouldBe(Gth);
        plan.Entrega.IdTipoMov.ShouldBe(51);
        plan.Entrega.IdEntidad.ShouldBe(Gth);
    }

    [Fact]
    public void Con_el_1053_el_egreso_y_el_movimiento_del_motivo_conservan_sus_cifras()
    {
        var calculo = CalculadoraEnsamble.Calcular(Esperanza, EnsamblePos1053.Entrada());
        var doc = Crear();
        doc.IdEnsamblePos = 1053;

        var plan = PlanAplicacion.Armar(doc, calculo, Tipos, Usuario, FechaAplicacion, SentidoMovimiento.Salida);

        plan.Egreso.TotalCosto.Valor.ShouldBe(87.20401m);
        // El costo formulado de los ítems (87.20404) es el que ya escribían ingreso y recepción; el 87.20402 es la
        // suma por ítem de la vista previa, que no interviene en el plan.
        plan.Ingreso.TotalCosto.Valor.ShouldBe(87.20404m);
        plan.Recepcion.TotalCosto.Valor.ShouldBe(87.20404m);
        plan.Motivo.TotalCosto.Valor.ShouldBe(87.20404m);
        plan.Motivo.Renglones.Select(Firma).ShouldBe(plan.Recepcion.Renglones.Select(Firma));
    }

    [Fact]
    public void Sin_motivo_no_se_arma_el_plan()
    {
        var doc = EnsamblePos.Crear(Esperanza, "87101adf-e0c5-485c-be10-6255c1baac75", new DateTime(2026, 10, 26, 12, 40, 0));
        doc.CambiarEncabezado(null, "texto", new BodegaDestino(Gth));

        Should.Throw<ReglaNegocioException>(() => Armar(doc));
    }
}
