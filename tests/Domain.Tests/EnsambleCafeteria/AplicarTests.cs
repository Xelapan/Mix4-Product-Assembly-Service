using Domain.Tests.Datos;
using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.EnsambleCafeteria;

/// <summary>
/// Aplicación del ensamble: <c>VerificarAplicable</c>, <c>VerificarCalculo</c> y <c>Aplicar</c>.
/// </summary>
public class AplicarTests
{
    private static readonly DateTime FechaEnsamblePos = new(2026, 10, 26, 12, 40, 0);
    private static readonly DateTime FechaAplicacion = new(2026, 10, 27, 12, 30, 0);
    private const string UsuarioFijo = "87101adf-e0c5-485c-be10-6255c1baac75";
    private const int Esperanza = 59, Gth = 70373;

    /// <summary>Calculo del 1052 en Esperanza: aplicable (sin faltantes y cuadra).</summary>
    private static ResultadoCalculo CalculoAplicable() =>
        CalculadoraEnsamble.Calcular(Esperanza, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

    private static EnsamblePos EnsamblePosConDestino(bool conRenglon = true, int? destino = Gth)
    {
        var doc = EnsamblePos.Crear(Esperanza, UsuarioFijo, FechaEnsamblePos);
        doc.CambiarEncabezado(Motivo.De(43), "Almuerzo personal turno mañana",
            destino.HasValue ? new BodegaDestino(destino.Value) : null);
        if (conRenglon)
            doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha);
        return doc;
    }

    #region VerificarAplicable

    [Fact]
    public void VerificarAplicable_borrador_con_renglones_y_destino_no_lanza()
    {
        Should.NotThrow(() => EnsamblePosConDestino().VerificarAplicable());
    }

    [Fact]
    public void VerificarAplicable_rechaza_un_ensamble_aplicado()
    {
        var doc = EnsamblePosConDestino();
        doc.EnviarYAplicar(CalculoAplicable(), new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.VerificarAplicable());

        ex.Message.ShouldBe("El ensamble ya fue aplicado.");
    }

    [Fact]
    public void VerificarAplicable_rechaza_un_ensamble_sin_renglones()
    {
        var doc = EnsamblePosConDestino(conRenglon: false);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.VerificarAplicable());

        ex.Message.ShouldContain("renglones");
    }

    [Fact]
    public void VerificarAplicable_rechaza_un_ensamble_sin_destino()
    {
        var doc = EnsamblePosConDestino(destino: null);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.VerificarAplicable());

        ex.Message.ShouldBe("Debe elegir la bodega destino para aplicar.");
    }

    #endregion

    #region VerificarCalculo

    [Fact]
    public void VerificarCalculo_acepta_un_calculo_aplicable()
    {
        Should.NotThrow(() => EnsamblePosConDestino().VerificarCalculo(CalculoAplicable()));
    }

    [Fact]
    public void VerificarCalculo_con_faltantes_lanza_FaltanteExistenciasException_con_el_faltante_de_Pan()
    {
        var calculo = CalculadoraEnsamble.Calcular(ParqueCentral.Id, EnsamblePos1052.Entrada(ParqueCentral.Existencias));

        var ex = Should.Throw<FaltanteExistenciasException>(() => EnsamblePosConDestino().VerificarCalculo(calculo));

        var faltante = ex.Faltantes.ShouldHaveSingleItem();
        faltante.IdArticulo.ShouldBe(EnsamblePos1052.PanQ050);
        faltante.Nombre.ShouldBe("Pan Q0.50");
        faltante.Requerido.Valor.ShouldBe(24.00000m);
        faltante.Existencia.Valor.ShouldBe(0.00000m);
        faltante.Falta.Valor.ShouldBe(24.00000m);
        ex.Message.ShouldBe("faltan 24.00000 Pan Q0.50");
    }

    [Fact]
    public void VerificarCalculo_no_aplicable_sin_faltantes_lanza_ReglaNegocioException_con_los_motivos()
    {
        var calculo = CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(80030, 1), Item(80032, 1)],
            new Dictionary<int, FormulacionArticulo>
            {
                [80030] = Formula(Insumo(80031, "insumo", 1.00000m, 1.00000m)),
                [80032] = Formula(Insumo(80031, "insumo", 1.00000m, 2.00000m)),
            },
            new Dictionary<int, ArticuloCatalogo>
            {
                [80030] = Articulo(80030, "Plato"),
                [80032] = Articulo(80032, "Plato B"),
            },
            Existencias((80031, 5.00000m))));
        calculo.Faltantes.ShouldBeEmpty();
        calculo.EsAplicable.ShouldBeFalse();

        var ex = Should.Throw<ReglaNegocioException>(() => EnsamblePosConDestino().VerificarCalculo(calculo));

        ex.Message.ShouldContain("el costo formulado no cuadra con las materias primas");
    }

    #endregion

    #region Aplicar

    [Fact]
    public void Aplicar_deja_el_ensamble_aplicado_con_fecha_y_los_cinco_numeros()
    {
        var doc = EnsamblePosConDestino();

        doc.EnviarYAplicar(CalculoAplicable(), new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001);

        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
        doc.FechaAplicado.ShouldBe(FechaAplicacion);
        doc.IdEgreso.ShouldBe(1);
        doc.IdIngreso.ShouldBe(2);
        doc.IdEnsamble.ShouldBe(3);
        doc.IdRecepcion.ShouldBe(4);
        doc.IdEntrega.ShouldBe(5);
    }

    [Fact]
    public void Aplicar_un_ensamble_ya_aplicado_se_rechaza_y_no_cambia_nada()
    {
        var doc = EnsamblePosConDestino();
        doc.EnviarYAplicar(CalculoAplicable(), new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001);

        var ex = Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(CalculoAplicable(), new MovimientosAplicados(6, 7, 8, 9, 10, 6), FechaAplicacion.AddHours(1), idResponsable: 98001, idUsuarioAplico: UsuarioFijo));

        ex.Message.ShouldBe("El ensamble ya fue aplicado.");
        doc.IdEgreso.ShouldBe(1);
        doc.FechaAplicado.ShouldBe(FechaAplicacion);
    }

    [Fact]
    public void Aplicar_con_faltantes_lanza_y_el_ensamble_sigue_en_borrador()
    {
        var doc = EnsamblePosConDestino();
        var calculo = CalculadoraEnsamble.Calcular(ParqueCentral.Id, EnsamblePos1052.Entrada(ParqueCentral.Existencias));

        Should.Throw<FaltanteExistenciasException>(() =>
            doc.Aplicar(calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001, idUsuarioAplico: UsuarioFijo));

        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        doc.FechaAplicado.ShouldBeNull();
        doc.IdEgreso.ShouldBeNull();
    }

    [Fact]
    public void Aplicar_sin_destino_se_rechaza_y_el_ensamble_sigue_en_borrador()
    {
        var doc = EnsamblePosConDestino(destino: null);

        Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(CalculoAplicable(), new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001, idUsuarioAplico: UsuarioFijo));

        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    #endregion
}
