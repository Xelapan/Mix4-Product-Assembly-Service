using Domain.Tests.Datos;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Model;
using mix4_product_assembly_service.Domain.Puertos;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.Ensamble;

public class TrasladoPanaderiaTests
{
    private const int IdCafeteria = 269;
    private const int IdPanaderia = 271;
    private const int IdDestino = 70373;
    private const int IdPlatillo = 1001;
    private const int IdPan = 5679;
    private const int IdHuevo = 5680;

    private static EntradaCalculo CrearEntrada(
        decimal stockPan,
        decimal stockHuevo,
        int? idPanaderiaHermana = IdPanaderia,
        IReadOnlySet<int>? cubiertos = null,
        decimal requeridoPan = 5m,
        decimal requeridoHuevo = 2m)
    {
        var items = new[] { new ItemSolicitado(IdPlatillo, new Cantidad(1m)) };
        var catalogo = new Dictionary<int, ArticuloCatalogo>
        {
            [IdPlatillo] = new(IdPlatillo, "Chapín", new Monto(0m), new Monto(25m))
        };
        var insumos = new List<Insumo>
        {
            new(IdPan, "Pan Q1.00", new Cantidad(requeridoPan), new Monto(1m), new Monto(1.5m), false, ControlExistencias: true),
            new(IdHuevo, "Huevo", new Cantidad(requeridoHuevo), new Monto(2m), new Monto(3m), false, ControlExistencias: true)
        };
        var formulaciones = new Dictionary<int, FormulacionArticulo>
        {
            [IdPlatillo] = new(1, insumos)
        };
        var existencias = new Dictionary<int, Cantidad>
        {
            [IdPan] = new Cantidad(stockPan),
            [IdHuevo] = new Cantidad(stockHuevo)
        };

        return new EntradaCalculo(
            items, formulaciones, catalogo, existencias,
            idPanaderiaHermana, cubiertos ?? new HashSet<int> { IdPan });
    }

    [Fact]
    public void Faltante_total_en_articulo_cubierto_con_hermana_no_genera_faltante_y_traslada_todo()
    {
        var resultado = CalculadoraEnsamble.Calcular(IdCafeteria, CrearEntrada(stockPan: 0m, stockHuevo: 10m));

        resultado.EsAplicable.ShouldBeTrue();
        resultado.Faltantes.ShouldBeEmpty();
        resultado.Motivos.ShouldBeEmpty();
        resultado.IdPanaderiaHermana.ShouldBe(IdPanaderia);
        resultado.Traslados.Count.ShouldBe(1);
        resultado.Traslados[0].IdArticulo.ShouldBe(IdPan);
        resultado.Traslados[0].Cantidad.Valor.ShouldBe(5.00000m);
    }

    [Fact]
    public void Stock_parcial_en_cafeteria_traslada_solo_el_faltante()
    {
        var resultado = CalculadoraEnsamble.Calcular(IdCafeteria, CrearEntrada(stockPan: 1m, stockHuevo: 10m));

        resultado.EsAplicable.ShouldBeTrue();
        resultado.Faltantes.ShouldBeEmpty();
        resultado.Traslados.Count.ShouldBe(1);
        resultado.Traslados[0].Cantidad.Valor.ShouldBe(4.00000m);
    }

    [Fact]
    public void Stock_negativo_en_cafeteria_traslada_la_cantidad_requerida_completa()
    {
        var resultado = CalculadoraEnsamble.Calcular(IdCafeteria, CrearEntrada(stockPan: -2m, stockHuevo: 10m));

        resultado.EsAplicable.ShouldBeTrue();
        resultado.Traslados.Count.ShouldBe(1);
        resultado.Traslados[0].Cantidad.Valor.ShouldBe(5.00000m);
    }

    [Fact]
    public void Stock_suficiente_en_cafeteria_no_genera_traslado()
    {
        var resultado = CalculadoraEnsamble.Calcular(IdCafeteria, CrearEntrada(stockPan: 5m, stockHuevo: 10m));

        resultado.EsAplicable.ShouldBeTrue();
        resultado.Faltantes.ShouldBeEmpty();
        resultado.Traslados.ShouldBeEmpty();
    }

    [Fact]
    public void Sin_panaderia_hermana_reporta_faltante_normal()
    {
        var resultado = CalculadoraEnsamble.Calcular(
            IdCafeteria, CrearEntrada(stockPan: 0m, stockHuevo: 10m, idPanaderiaHermana: null));

        resultado.EsAplicable.ShouldBeFalse();
        resultado.Faltantes.Select(f => f.IdArticulo).ShouldBe([IdPan]);
        resultado.Traslados.ShouldBeEmpty();
    }

    [Fact]
    public void Articulo_no_cubierto_sin_existencia_bloquea_aunque_haya_panaderia_hermana()
    {
        var resultado = CalculadoraEnsamble.Calcular(
            IdCafeteria, CrearEntrada(stockPan: 5m, stockHuevo: 0m));

        resultado.EsAplicable.ShouldBeFalse();
        resultado.Faltantes.Select(f => f.IdArticulo).ShouldBe([IdHuevo]);
        resultado.Traslados.ShouldBeEmpty();
    }

    [Fact]
    public void PlanAplicacion_crea_traslados_20_y_19_con_observacion_del_ensamble_y_los_omite_si_no_hacen_falta()
    {
        var ensamble = EnsamblePos.Crear(IdCafeteria, "usr", new DateTime(2026, 12, 8));
        ensamble.IdEnsamblePos = 555;
        ensamble.CambiarEncabezado(Motivo.De(43, "Consumo Personal"), "Nota", new BodegaDestino(IdDestino));
        ensamble.AgregarRenglon(IdPlatillo, new Cantidad(1m), [], new ConfiguracionPlatillo(IdPlatillo, true, new Dictionary<string, IReadOnlySet<int>>()));

        var tipos = new TipoOperacion
        {
            EnsambleIngreso = 22,
            EnsambleEgreso = 23,
            RecepcionProducto = 50,
            EntregaProducto = 51,
            TrasladoEgreso = 20,
            TrasladoIngreso = 19
        };
        var usuario = Guid.NewGuid();
        var fecha = new DateTime(2026, 12, 8, 10, 0, 0);

        var conFaltante = CalculadoraEnsamble.Calcular(IdCafeteria, CrearEntrada(stockPan: 1m, stockHuevo: 10m));
        var planConTraslado = PlanAplicacion.Armar(ensamble, conFaltante, tipos, usuario, fecha, SentidoMovimiento.Salida, "Ana");

        planConTraslado.TrasladoEgreso.ShouldNotBeNull();
        planConTraslado.TrasladoEgreso.IdTipoMov.ShouldBe(20);
        planConTraslado.TrasladoEgreso.Sentido.ShouldBe(SentidoMovimiento.Salida);
        planConTraslado.TrasladoEgreso.IdBodega.ShouldBe(IdPanaderia);
        planConTraslado.TrasladoEgreso.IdEntidad.ShouldBe(IdCafeteria);
        planConTraslado.TrasladoEgreso.Observaciones.ShouldContain("Ensamble 555");
        planConTraslado.TrasladoEgreso.Renglones.Single().Cantidad.Valor.ShouldBe(4m);

        planConTraslado.TrasladoIngreso.ShouldNotBeNull();
        planConTraslado.TrasladoIngreso.IdTipoMov.ShouldBe(19);
        planConTraslado.TrasladoIngreso.Sentido.ShouldBe(SentidoMovimiento.Entrada);
        planConTraslado.TrasladoIngreso.IdBodega.ShouldBe(IdCafeteria);
        planConTraslado.TrasladoIngreso.IdEntidad.ShouldBe(IdPanaderia);
        planConTraslado.TrasladoIngreso.Observaciones.ShouldContain("Ensamble 555");
        planConTraslado.TrasladoIngreso.Renglones.Single().Cantidad.Valor.ShouldBe(4m);

        ensamble.Aplicar(conFaltante, new MovimientosAplicados(1, 2, 3, 4, 5, 6, 2001, 2002), fecha, 98001, "usr");
        ensamble.IdTrasladoEgreso.ShouldBe(2001);
        ensamble.IdTrasladoIngreso.ShouldBe(2002);

        var sinFaltante = CalculadoraEnsamble.Calcular(IdCafeteria, CrearEntrada(stockPan: 10m, stockHuevo: 10m));
        var planSinTraslado = PlanAplicacion.Armar(ensamble, sinFaltante, tipos, usuario, fecha, SentidoMovimiento.Salida, "Ana");
        planSinTraslado.TrasladoEgreso.ShouldBeNull();
        planSinTraslado.TrasladoIngreso.ShouldBeNull();
    }
}
