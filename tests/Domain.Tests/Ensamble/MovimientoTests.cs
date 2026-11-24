using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Model;
using Shouldly;

namespace Domain.Tests.Ensamble;

/// <summary>
/// Reglas del movimiento de inventario y su observación.
/// </summary>
public class MovimientoTests
{
    private static readonly DateTime Fecha = new(2026, 10, 27, 12, 30, 0);
    private static readonly Guid Usuario = Guid.Parse("a1111111-1111-1111-1111-111111111111");
    private const int Pollo = 15709, Chuleta = 25523, Limonada = 18182;

    private static MovimientoDomain Egreso(string observacion = "Ensamble 1052") =>
        MovimientoDomain.EnsambleEgreso(Fecha, 59, observacion, Usuario, 23);

    private static Cantidad C(decimal valor) => new(valor);
    private static Monto M(decimal valor) => new(valor);

    [Fact]
    public void Costo_cero_y_precio_cero_se_aceptan()
    {
        var movimiento = Egreso();

        movimiento.IncluirRenglon(Limonada, C(6m), M(0.00000m), M(0.00000m));

        var renglon = movimiento.Renglones.Single();
        renglon.Costo.Valor.ShouldBe(0.00000m);
        renglon.Precio.Valor.ShouldBe(0.00000m);
        movimiento.TotalCosto.Valor.ShouldBe(0.00000m);
        movimiento.TotalPrecio.Valor.ShouldBe(0.00000m);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.00001")]
    [InlineData("-3")]
    public void Cantidad_cero_o_negativa_se_rechaza(string cantidad)
    {
        var movimiento = Egreso();

        Should.Throw<ReglaNegocioException>(() =>
            movimiento.IncluirRenglon(Pollo, C(decimal.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture)),
                M(39m), M(9.19548m)));

        movimiento.Renglones.ShouldBeEmpty();
    }

    [Fact]
    public void Segundo_renglon_del_mismo_articulo_se_rechaza()
    {
        var movimiento = Egreso();
        movimiento.IncluirRenglon(Pollo, C(6m), M(39m), M(9.19548m));

        Should.Throw<ReglaNegocioException>(() =>
            movimiento.IncluirRenglon(Pollo, C(2m), M(39m), M(9.19548m)));

        movimiento.Renglones.Count.ShouldBe(1);
    }

    [Fact]
    public void TotalCosto_es_la_suma_de_cantidad_por_costo_a_cinco_decimales()
    {
        var movimiento = Egreso();

        movimiento.IncluirRenglon(Pollo, C(6m), M(39m), M(9.19548m));      // 55.17288
        movimiento.IncluirRenglon(Chuleta, C(2m), M(39m), M(8.99391m));    // 17.98782

        movimiento.TotalCosto.Valor.ShouldBe(73.16070m);
        movimiento.TotalPrecio.Valor.ShouldBe(312.00000m);
    }

    [Fact]
    public void Los_totales_redondean_cada_renglon_antes_de_sumar()
    {
        var movimiento = Egreso();

        // 0.03314 × 18.94743 = 0.627918 → 0.62792; 0.00001 × 0.5 = 0.000005 → 0.00001 (la mitad se aleja del cero).
        movimiento.IncluirRenglon(Pollo, C(0.03314m), M(0m), M(18.94743m));
        movimiento.IncluirRenglon(Chuleta, C(0.00001m), M(0m), M(0.5m));

        movimiento.TotalCosto.Valor.ShouldBe(0.62793m);
    }

    [Fact]
    public void IdUsuario_es_un_Guid()
    {
        Egreso().IdUsuario.ShouldBe(Usuario);
        typeof(MovimientoDomain).GetProperty(nameof(MovimientoDomain.IdUsuario))!.PropertyType.ShouldBe(typeof(Guid));
    }

    [Theory]
    [InlineData("Ensamble 1052 · Consumo Personal - Almuerzo personal turno mañana")]
    [InlineData("Ensamble 1052")]
    public void La_observacion_es_la_recibida_en_todos_los_tipos(string observacion)
    {
        MovimientoDomain.EnsambleEgreso(Fecha, 59, observacion, Usuario, 23).Observaciones.ShouldBe(observacion);
        MovimientoDomain.EnsambleIngreso(Fecha, 59, observacion, Usuario, 22).Observaciones.ShouldBe(observacion);
        MovimientoDomain.RecepcionProducto(Fecha, 70373, 59, observacion, Usuario, 50).Observaciones.ShouldBe(observacion);
        MovimientoDomain.EntregaProducto(Fecha, 59, 70373, observacion, Usuario, 51).Observaciones.ShouldBe(observacion);

        MovimientoDomain.EnsambleEgreso(Fecha, 59, observacion, Usuario, 23).Observaciones
            .ShouldNotContain("Ensamble Ingreso: MovimientoDomain No.");
    }

    [Fact]
    public void Egreso_es_salida_de_la_cafeteria_con_ella_misma_como_entidad()
    {
        var m = MovimientoDomain.EnsambleEgreso(Fecha, 59, "Ensamble 1052", Usuario, 23);

        m.Sentido.ShouldBe(SentidoMovimiento.Salida);
        m.IdTipoMov.ShouldBe(23);
        m.IdBodega.ShouldBe(59);
        m.IdEntidad.ShouldBe(59);
        m.Fecha.ShouldBe(Fecha);
    }

    [Fact]
    public void Ingreso_es_entrada_a_la_cafeteria_con_ella_misma_como_entidad()
    {
        var m = MovimientoDomain.EnsambleIngreso(Fecha, 59, "Ensamble 1052", Usuario, 22);

        m.Sentido.ShouldBe(SentidoMovimiento.Entrada);
        m.IdTipoMov.ShouldBe(22);
        m.IdBodega.ShouldBe(59);
        m.IdEntidad.ShouldBe(59);
    }

    [Fact]
    public void Recepcion_es_entrada_al_destino_con_el_origen_como_entidad()
    {
        var m = MovimientoDomain.RecepcionProducto(Fecha, 70373, 59, "Ensamble 1052", Usuario, 50);

        m.Sentido.ShouldBe(SentidoMovimiento.Entrada);
        m.IdTipoMov.ShouldBe(50);
        m.IdBodega.ShouldBe(70373);
        m.IdEntidad.ShouldBe(59);
    }

    [Fact]
    public void Entrega_es_salida_del_origen_con_el_destino_como_entidad()
    {
        var m = MovimientoDomain.EntregaProducto(Fecha, 59, 70373, "Ensamble 1052", Usuario, 51);

        m.Sentido.ShouldBe(SentidoMovimiento.Salida);
        m.IdTipoMov.ShouldBe(51);
        m.IdBodega.ShouldBe(59);
        m.IdEntidad.ShouldBe(70373);
    }

    [Fact]
    public void Valores_fijos_del_ensamble_estado_uno_y_sin_reclasificar()
    {
        var m = Egreso();

        m.Estado.ShouldBe(1);
        m.Reclasificado.ShouldBeFalse();
    }
}
