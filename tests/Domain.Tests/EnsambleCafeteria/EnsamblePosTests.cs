using Domain.Tests.Datos;
using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class EnsamblePosTests
{
    private static readonly DateTime FechaFija = new(2026, 10, 26, 12, 40, 0);
    private const string UsuarioFijo = "87101adf-e0c5-485c-be10-6255c1baac75";

    #region Creación y captura básica

    [Fact]
    public void Crear_InicializaBorradorSinRenglones()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.IdBodega.ShouldBe(59);
        doc.IdUsuario.ShouldBe(UsuarioFijo);
        doc.Fecha.ShouldBe(FechaFija);
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        doc.Renglones.ShouldBeEmpty();
        doc.Destino.ShouldBeNull();
        doc.Motivo.ShouldBeNull();
        doc.Observacion.Texto.ShouldBeNull();
    }

    [Fact]
    public void AgregarRenglones_EnsamblePos1052_CreaTresRenglonesConSusOpciones()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.AgregarRenglon(15709, new Cantidad(4), [
            new OpcionElegida("GUARNICION_1", 6469),
            new OpcionElegida("BEBIDA", 18182),
            new OpcionElegida("PAN_16", 6545)
        ], Configuraciones.PolloALaPlancha);

        doc.AgregarRenglon(15709, new Cantidad(2), [
            new OpcionElegida("GUARNICION_1", 6469),
            new OpcionElegida("BEBIDA", 6608),
            new OpcionElegida("PAN_16", 27738)
        ], Configuraciones.PolloALaPlancha);

        doc.AgregarRenglon(25523, new Cantidad(2), [
            new OpcionElegida("GUARNICION_1", 6540),
            new OpcionElegida("GUARNICION_2", 18817),
            new OpcionElegida("BEBIDA_FRIA", 18182),
            new OpcionElegida("PAN_14", 6545),
            new OpcionElegida("PAN_16", 27739)
        ], Configuraciones.ChuletaCerdo);

        doc.Renglones.Count.ShouldBe(3);
        doc.Renglones[0].Opciones.Count.ShouldBe(3);
        doc.Renglones[1].Opciones.Count.ShouldBe(3);
        doc.Renglones[2].Opciones.Count.ShouldBe(5);
    }

    [Fact]
    public void AgregarRenglon_CordonBleuConCuatroDeSeisTipos_GuardaConCuatroOpciones()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.AgregarRenglon(6508, new Cantidad(1), [
            new OpcionElegida("GUARNICION_1", 6540),
            new OpcionElegida("GUARNICION_2", 6541),
            new OpcionElegida("BEBIDA", 18182),
            new OpcionElegida("PAN_16", 27738)
        ], Configuraciones.CordonBleu);

        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Opciones.Count.ShouldBe(4);
    }

    [Fact]
    public void AgregarRenglon_SinOpciones_EsValido()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.AgregarRenglon(15709, new Cantidad(2), Array.Empty<OpcionElegida>(), Configuraciones.PolloALaPlancha);

        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Opciones.ShouldBeEmpty();
    }

    #endregion

    #region Invariantes de Renglón y Agrupación

    [Fact]
    public void AgregarRenglon_Identico_SumaCantidadAlExistente()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        var r1 = doc.AgregarRenglon(15709, new Cantidad(3), [
            new OpcionElegida("GUARNICION_1", 6469),
            new OpcionElegida("BEBIDA", 18182),
            new OpcionElegida("PAN_16", 6545)
        ], Configuraciones.PolloALaPlancha);

        var r2 = doc.AgregarRenglon(15709, new Cantidad(1), [
            new OpcionElegida("PAN_16", 6545),
            new OpcionElegida("GUARNICION_1", 6469),
            new OpcionElegida("BEBIDA", 18182)
        ], Configuraciones.PolloALaPlancha);

        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(4.00000m);
        r1.ShouldBe(r2);
    }

    [Fact]
    public void AgregarRenglon_DosOpcionesEnMismoTipo_LanzaExcepcionYNoModificaEnsamble()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        Should.Throw<ReglaNegocioException>(() =>
            doc.AgregarRenglon(15709, new Cantidad(1), [
                new OpcionElegida("BEBIDA", 6584),
                new OpcionElegida("BEBIDA", 18182)
            ], Configuraciones.PolloALaPlancha));

        doc.Renglones.ShouldBeEmpty();
    }

    [Fact]
    public void AgregarRenglon_OpcionNoConfiguradaParaElPlatillo_LanzaExcepcion()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        Should.Throw<ReglaNegocioException>(() =>
            doc.AgregarRenglon(15709, new Cantidad(1), [
                new OpcionElegida("GUARNICION_1", 99999)
            ], Configuraciones.PolloALaPlancha));
    }

    [Fact]
    public void AgregarRenglon_PlatilloSinFormulaAutorizada_LanzaExcepcion()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        Should.Throw<ReglaNegocioException>(() =>
            doc.AgregarRenglon(80600, new Cantidad(1), [
                new OpcionElegida("GUARNICION_1", 6540)
            ], Configuraciones.SinFormula));
    }

    [Fact]
    public void AgregarRenglon_RedondeaCantidadA5DecimalesConAwayFromZero()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.AgregarRenglon(15709, new Cantidad(1.234565m), [], Configuraciones.PolloALaPlancha);

        doc.Renglones[0].Cantidad.Valor.ShouldBe(1.23457m);
    }

    [Fact]
    public void AgregarRenglon_MismaOpcionUnicaEnTiposConMismaFirma_SeFusionan()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.AgregarRenglon(6508, new Cantidad(1), [new OpcionElegida("GUARNICION_1", 6540)], Configuraciones.CordonBleu);
        doc.AgregarRenglon(6508, new Cantidad(2), [new OpcionElegida("GUARNICION_1", 6540)], Configuraciones.CordonBleu);

        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(3.00000m);
    }

    #endregion

    #region Encabezado y Observación Final

    [Fact]
    public void CambiarEncabezado_MotivoYObservaciones_GeneraObservacionFinalFormateada()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.CambiarEncabezado(Motivo.De(43), "Almuerzo personal turno mañana", new BodegaDestino(70373));

        doc.ObservacionFinal.ShouldBe("Consumo Personal - Almuerzo personal turno mañana");
        doc.Destino.ShouldNotBeNull();
        doc.Destino!.IdEntidad.ShouldBe(70373);
    }

    [Fact]
    public void CambiarEncabezado_SoloMotivo_ObservacionFinalEsNombreDelMotivo()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.CambiarEncabezado(Motivo.De(46), null, null);

        doc.ObservacionFinal.ShouldBe("Capacitaciones");
    }

    [Fact]
    public void CambiarEncabezado_SoloTexto_ObservacionFinalEsElTexto()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.CambiarEncabezado(null, "Consumo extraordinario", null);

        doc.ObservacionFinal.ShouldBe("Consumo extraordinario");
    }

    [Fact]
    public void CambiarEncabezado_SinMotivoNiTexto_ObservacionFinalEsVacia()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        doc.CambiarEncabezado(null, "   ", null);

        doc.ObservacionFinal.ShouldBeEmpty();
    }

    [Fact]
    public void CambiarEncabezado_DestinoIgualABodegaOrigen_LanzaExcepcion()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        Should.Throw<ReglaNegocioException>(() =>
            doc.CambiarEncabezado(Motivo.De(43), null, new BodegaDestino(59)));
    }

    #endregion

    #region Edición, Eliminación y Bloqueo al Aplicar

    [Fact]
    public void EditarRenglon_CambiaCantidadYOpciones()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);
        var idRenglon = doc.AgregarRenglon(15709, new Cantidad(1), [new OpcionElegida("GUARNICION_1", 6469)], Configuraciones.PolloALaPlancha);

        doc.EditarRenglon(idRenglon, new Cantidad(5), [new OpcionElegida("BEBIDA", 18182)], Configuraciones.PolloALaPlancha);

        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(5.00000m);
        doc.Renglones[0].Opciones[0].IdArticulo.ShouldBe(18182);
    }

    [Fact]
    public void EditarRenglon_DejaIdenticoAOtro_FusionaYDesapareceEditado()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);
        var r1 = doc.AgregarRenglon(15709, new Cantidad(2), [new OpcionElegida("GUARNICION_1", 6469)], Configuraciones.PolloALaPlancha);
        var r2 = doc.AgregarRenglon(15709, new Cantidad(3), [new OpcionElegida("BEBIDA", 18182)], Configuraciones.PolloALaPlancha);

        doc.EditarRenglon(r2, new Cantidad(3), [new OpcionElegida("GUARNICION_1", 6469)], Configuraciones.PolloALaPlancha);

        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].IdRenglon.ShouldBe(r1);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(5.00000m);
    }

    [Fact]
    public void EliminarRenglon_QuitaRenglonExistente()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);
        var r1 = doc.AgregarRenglon(15709, new Cantidad(1), [], Configuraciones.PolloALaPlancha);
        var r2 = doc.AgregarRenglon(25523, new Cantidad(1), [], Configuraciones.ChuletaCerdo);

        doc.EliminarRenglon(r1);

        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].IdRenglon.ShouldBe(r2);
    }

    [Fact]
    public void EliminarRenglon_IdInexistente_LanzaExcepcion()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);

        Should.Throw<ReglaNegocioException>(() => doc.EliminarRenglon(9999));
    }

    [Fact]
    public void EnsamblePosAplicado_BloqueaTodasLasMutaciones()
    {
        var doc = EnsamblePos.Crear(59, UsuarioFijo, FechaFija);
        var r1 = doc.AgregarRenglon(15709, new Cantidad(1), [], Configuraciones.PolloALaPlancha);
        doc.CambiarEncabezado(Motivo.De(43), null, new BodegaDestino(70373));
        doc.EnviarYAplicar(
            CalculadoraEnsamble.Calcular(59, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza)),
            new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaFija, idResponsable: 98001);

        Should.Throw<ReglaNegocioException>(() =>
            doc.CambiarEncabezado(Motivo.De(43), "test", null));

        Should.Throw<ReglaNegocioException>(() =>
            doc.AgregarRenglon(15709, new Cantidad(1), [], Configuraciones.PolloALaPlancha));

        Should.Throw<ReglaNegocioException>(() =>
            doc.EditarRenglon(r1, new Cantidad(2), [], Configuraciones.PolloALaPlancha));

        Should.Throw<ReglaNegocioException>(() =>
            doc.EliminarRenglon(r1));
    }

    #endregion
}
