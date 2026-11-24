using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Model;
using Shouldly;

namespace Domain.Tests.Ensamble;

/// <summary>
/// Armado de los cuatro movimientos con el ensamble 1052 de Cafeteria Esperanza hacia GTH y la sandía del 1053.
/// </summary>
public class PlanAplicacionTests
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime FechaAplicacion = new(2026, 10, 27, 12, 30, 0);
    private static readonly Guid Usuario = Guid.Parse("a1111111-1111-1111-1111-111111111111");
    private static readonly TipoOperacion Tipos = new()
        { EnsambleEgreso = 23, EnsambleIngreso = 22, RecepcionProducto = 50, EntregaProducto = 51 };

    private const string ObservacionEsperada = "Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana";

    // Limonada con precio sintético 3.00000: por eso el total de precio del ingreso es 418.00000.
    private static readonly ResultadoCalculo Calculo1052 = CalculadoraEnsamble.Calcular(Esperanza,
        EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

    private static EnsamblePos CrearEnsamblePos(int idEnsamblePos, bool conMotivoYTexto, int destino = Gth)
    {
        var doc = EnsamblePos.Crear(Esperanza, "87101adf-e0c5-485c-be10-6255c1baac75",
            new DateTime(2026, 10, 26, 12, 40, 0));
        doc.IdEnsamblePos = idEnsamblePos;
        doc.CambiarEncabezado(
            conMotivoYTexto ? Motivo.De(43) : Motivo.Reconstruir(1116),   // el plan exige motivo; sin nombre ni texto no aporta a la observación
            conMotivoYTexto ? "Almuerzo personal turno mañana" : null,
            new BodegaDestino(destino));
        return doc;
    }

    private static MovimientosPlaneados Armar(ResultadoCalculo calculo, EnsamblePos ensamblePos) =>
        PlanAplicacion.Armar(ensamblePos, calculo, Tipos, Usuario, FechaAplicacion, SentidoMovimiento.Salida);

    private static readonly MovimientosPlaneados Plan1052 = Armar(Calculo1052, CrearEnsamblePos(1052, conMotivoYTexto: true));

    #region Egreso 23

    [Fact]
    public void Egreso_tipo_23_en_la_cafeteria_con_14_lineas_y_los_totales_del_ensamble()
    {
        var egreso = Plan1052.Egreso;

        egreso.IdTipoMov.ShouldBe(23);
        egreso.IdBodega.ShouldBe(Esperanza);
        egreso.IdEntidad.ShouldBe(Esperanza);
        egreso.Sentido.ShouldBe(SentidoMovimiento.Salida);
        egreso.Renglones.Count.ShouldBe(14);
        egreso.TotalCosto.Valor.ShouldBe(90.27025m);
        egreso.TotalPrecio.Valor.ShouldBe(20.53600m);
    }

    [Fact]
    public void Egreso_lleva_cantidad_precio_y_costo_de_las_materias_primas_del_ensamble()
    {
        var detalle = Plan1052.Egreso.Renglones.ToDictionary(r => r.IdArticulo);

        detalle[EnsamblePos1052.Pechuga].Cantidad.Valor.ShouldBe(1.21860m);
        detalle[EnsamblePos1052.Pechuga].Precio.Valor.ShouldBe(0.00000m);
        detalle[EnsamblePos1052.Pechuga].Costo.Valor.ShouldBe(24.35200m);
        detalle[EnsamblePos1052.Tocino].Precio.Valor.ShouldBe(19.00000m);
        detalle[EnsamblePos1052.PanQ050].Cantidad.Valor.ShouldBe(24.00000m);
        detalle[EnsamblePos1052.PanQ050].Precio.Valor.ShouldBe(0.50000m);
        detalle[EnsamblePos1052.PanQ050].Costo.Valor.ShouldBe(0.20328m);
        detalle[EnsamblePos1052.Cebolla].Precio.Valor.ShouldBe(3.50000m);
        detalle[EnsamblePos1052.ArrozPrecocido].Precio.Valor.ShouldBe(5.00000m);
        detalle[EnsamblePos1052.Aceite].Cantidad.Valor.ShouldBe(0.02364m);
    }

    [Fact]
    public void Egreso_no_trae_lineas_de_los_items_sin_formula()
    {
        var ids = Plan1052.Egreso.Renglones.Select(r => r.IdArticulo).ToHashSet();

        foreach (var id in new[] { EnsamblePos1052.JugoPapaya, EnsamblePos1052.PanSinMantequilla,
                     EnsamblePos1052.EnsaladaMixta, EnsamblePos1052.PanConMantequilla })
            ids.ShouldNotContain(id);
    }

    [Fact]
    public void Sandia_normal_y_gasto_son_una_sola_linea_del_egreso()
    {
        var calculo = CalculadoraEnsamble.Calcular(Esperanza, EnsamblePos1053.Entrada());

        var egreso = Armar(calculo, CrearEnsamblePos(1053, conMotivoYTexto: true)).Egreso;

        egreso.Renglones.Count.ShouldBe(22);   // 23 líneas de materias primas; la sandía normal y la de gasto se unen
        var sandia = egreso.Renglones.Single(r => r.IdArticulo == EnsamblePos1053.Sandia);
        sandia.Cantidad.Valor.ShouldBe(0.03314m);
        sandia.Costo.Valor.ShouldBe(18.94743m);
        Monto.De(sandia.Cantidad, sandia.Costo).Valor.ShouldBe(0.62792m);
    }

    #endregion

    #region Ingreso 22

    [Fact]
    public void Ingreso_tipo_22_en_la_cafeteria_con_10_lineas_y_los_totales_del_ensamble()
    {
        var ingreso = Plan1052.Ingreso;

        ingreso.IdTipoMov.ShouldBe(22);
        ingreso.IdBodega.ShouldBe(Esperanza);
        ingreso.IdEntidad.ShouldBe(Esperanza);
        ingreso.Sentido.ShouldBe(SentidoMovimiento.Entrada);
        ingreso.Renglones.Count.ShouldBe(10);
        ingreso.TotalCosto.Valor.ShouldBe(90.27024m);
        ingreso.TotalPrecio.Valor.ShouldBe(418.00000m);
    }

    [Fact]
    public void Ingreso_lleva_cantidad_precio_de_catalogo_y_costo_formulado_o_de_catalogo()
    {
        var detalle = Plan1052.Ingreso.Renglones.ToDictionary(r => r.IdArticulo);

        detalle[EnsamblePos1052.Pollo].Cantidad.Valor.ShouldBe(6.00000m);
        detalle[EnsamblePos1052.Pollo].Precio.Valor.ShouldBe(39.00000m);
        detalle[EnsamblePos1052.Pollo].Costo.Valor.ShouldBe(9.19548m);
        detalle[EnsamblePos1052.Chuleta].Costo.Valor.ShouldBe(8.99391m);
        detalle[EnsamblePos1052.PorcionEnsalada].Precio.Valor.ShouldBe(13.00000m);
        detalle[EnsamblePos1052.Arroz].Precio.Valor.ShouldBe(5.00000m);

        foreach (var id in new[] { EnsamblePos1052.JugoPapaya, EnsamblePos1052.PanSinMantequilla,
                     EnsamblePos1052.EnsaladaMixta, EnsamblePos1052.PanConMantequilla })
        {
            detalle[id].Cantidad.Valor.ShouldBe(2.00000m);
            detalle[id].Costo.Valor.ShouldBe(0.00000m);
            detalle[id].Precio.Valor.ShouldBe(0.00000m);
        }
    }

    #endregion

    #region Recepción 50 y entrega 51

    [Fact]
    public void Recepcion_tipo_50_en_el_destino_con_la_cafeteria_como_origen()
    {
        var recepcion = Plan1052.Recepcion;

        recepcion.IdTipoMov.ShouldBe(50);
        recepcion.IdBodega.ShouldBe(Gth);
        recepcion.IdEntidad.ShouldBe(Esperanza);
        recepcion.Sentido.ShouldBe(SentidoMovimiento.Entrada);
        recepcion.TotalCosto.Valor.ShouldBe(90.27024m);
        recepcion.TotalPrecio.Valor.ShouldBe(418.00000m);
    }

    [Fact]
    public void Entrega_tipo_51_en_la_cafeteria_con_el_destino_como_entidad()
    {
        var entrega = Plan1052.Entrega;

        entrega.IdTipoMov.ShouldBe(51);
        entrega.IdBodega.ShouldBe(Esperanza);
        entrega.IdEntidad.ShouldBe(Gth);
        entrega.Sentido.ShouldBe(SentidoMovimiento.Salida);
        entrega.TotalCosto.Valor.ShouldBe(90.27024m);
        entrega.TotalPrecio.Valor.ShouldBe(418.00000m);
    }

    [Fact]
    public void Recepcion_y_entrega_llevan_las_mismas_lineas_delIngreso()
    {
        var delIngreso = Plan1052.Ingreso.Renglones.Select(Firma).ToList();

        Plan1052.Recepcion.Renglones.Select(Firma).ShouldBe(delIngreso);
        Plan1052.Entrega.Renglones.Select(Firma).ShouldBe(delIngreso);
        Plan1052.Recepcion.Renglones.Count.ShouldBe(10);
        Plan1052.Entrega.Renglones.Count.ShouldBe(10);

        static (int, decimal, decimal, decimal) Firma(DetalleMovimientoDomain r) =>
            (r.IdArticulo, r.Cantidad.Valor, r.Precio.Valor, r.Costo.Valor);
    }

    #endregion

    #region Observación, usuario y fecha

    [Fact]
    public void Los_cinco_movimientos_llevan_la_observacion_con_motivo_y_texto()
    {
        foreach (var m in new[] { Plan1052.Egreso, Plan1052.Ingreso, Plan1052.Recepcion, Plan1052.Entrega, Plan1052.Motivo })
            m.Observaciones.ShouldBe(ObservacionEsperada);
    }

    [Fact]
    public void Sin_nombre_de_motivo_ni_texto_la_observacion_es_solo_el_numero_de_ensamble()
    {
        var plan = Armar(Calculo1052, CrearEnsamblePos(1052, conMotivoYTexto: false));

        foreach (var m in new[] { plan.Egreso, plan.Ingreso, plan.Recepcion, plan.Entrega, plan.Motivo })
            m.Observaciones.ShouldBe("Ensamble 1052");
    }

    [Fact]
    public void Los_cinco_movimientos_llevan_el_usuario_y_la_fecha_de_aplicacion()
    {
        foreach (var m in new[] { Plan1052.Egreso, Plan1052.Ingreso, Plan1052.Recepcion, Plan1052.Entrega, Plan1052.Motivo })
        {
            m.IdUsuario.ShouldBe(Usuario);
            m.Fecha.ShouldBe(FechaAplicacion);
            m.Estado.ShouldBe(1);
        }
    }

    #endregion
}
