using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Model;
using Shouldly;

namespace Domain.Tests.Model;

/// <summary>Movimiento del motivo: ocurre en el destino y su sentido lo dicta el factor del tipo de movimiento.</summary>
public class MovimientoMotivoTests
{
    private static readonly DateTime Fecha = new(2026, 10, 27, 12, 30, 0);
    private static readonly Guid Usuario = Guid.Parse("a1111111-1111-1111-1111-111111111111");
    private const int Gth = 70373, Pollo = 15709, Chuleta = 25523;

    private static MovimientoDomain Motivo(SentidoMovimiento sentido = SentidoMovimiento.Salida, int idTipoMov = 43) =>
        MovimientoDomain.MovimientoMotivo(Fecha, Gth, "Ensamble 1052 · Consumo Personal", Usuario, idTipoMov, sentido);

    [Fact]
    public void La_bodega_y_la_entidad_son_el_destino()
    {
        var movimiento = Motivo();

        movimiento.IdBodega.ShouldBe(Gth);
        movimiento.IdEntidad.ShouldBe(Gth);
    }

    [Theory]
    [InlineData(43)]
    [InlineData(1116)]
    public void Lleva_el_tipo_de_movimiento_del_motivo(int idTipoMov)
    {
        Motivo(idTipoMov: idTipoMov).IdTipoMov.ShouldBe(idTipoMov);
    }

    [Theory]
    [InlineData(SentidoMovimiento.Salida)]
    [InlineData(SentidoMovimiento.Entrada)]
    public void Conserva_el_sentido_recibido(SentidoMovimiento sentido)
    {
        Motivo(sentido).Sentido.ShouldBe(sentido);
    }

    [Fact]
    public void Lleva_fecha_usuario_observacion_y_estado_vigente()
    {
        var movimiento = Motivo();

        movimiento.Fecha.ShouldBe(Fecha);
        movimiento.IdUsuario.ShouldBe(Usuario);
        movimiento.Observaciones.ShouldBe("Ensamble 1052 · Consumo Personal");
        movimiento.Estado.ShouldBe(1);
    }

    [Fact]
    public void Acumula_los_totales_a_cinco_decimales()
    {
        var movimiento = Motivo();

        movimiento.IncluirRenglon(Pollo, new Cantidad(6m), new Monto(39m), new Monto(9.19548m));
        movimiento.IncluirRenglon(Chuleta, new Cantidad(2m), new Monto(40m), new Monto(8.99391m));

        movimiento.TotalCosto.Valor.ShouldBe(73.16070m);   // 6 x 9.19548 = 55.17288 y 2 x 8.99391 = 17.98782
        movimiento.TotalPrecio.Valor.ShouldBe(314.00000m);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void Cantidad_cero_o_negativa_se_rechaza(string cantidad)
    {
        var movimiento = Motivo();

        Should.Throw<ReglaNegocioException>(() =>
            movimiento.IncluirRenglon(Pollo,
                new Cantidad(decimal.Parse(cantidad, System.Globalization.CultureInfo.InvariantCulture)),
                new Monto(39m), new Monto(9.19548m)));

        movimiento.Renglones.ShouldBeEmpty();
    }

    [Fact]
    public void Un_articulo_repetido_se_rechaza()
    {
        var movimiento = Motivo();
        movimiento.IncluirRenglon(Pollo, new Cantidad(6m), new Monto(39m), new Monto(9.19548m));

        Should.Throw<ReglaNegocioException>(() =>
            movimiento.IncluirRenglon(Pollo, new Cantidad(1m), new Monto(39m), new Monto(9.19548m)));

        movimiento.Renglones.Count.ShouldBe(1);
    }
}
