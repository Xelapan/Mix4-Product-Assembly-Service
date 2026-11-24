using Domain.Tests.Datos;
using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.EnsambleCafeteria;

/// <summary>Revisión del destino: enviar, rechazar, aplicar desde «En revisión», plazo y bloqueo de edición.</summary>
public class RevisionTests
{
    private static readonly DateTime Lunes9 = new(2026, 11, 23, 9, 0, 0);
    private static readonly DateTime Lunes23 = new(2026, 11, 23, 23, 0, 0);
    private static readonly DateTime Martes18 = new(2026, 11, 24, 18, 0, 0);
    private static readonly TimeOnly HoraLimite = new(18, 0);
    private const string Cajero = "87101adf-e0c5-485c-be10-6255c1baac75";
    private const string Revisor = "22d87bdd-b966-4883-92c5-f8b1348edb10";
    private const string Sistema = "22D87BDD-B966-4883-92C5-F8B1348EDB10";
    private const int Esperanza = 59, Gth = 70373, Responsable = 98001;

    private static ResultadoCalculo CalculoAplicable() =>
        CalculadoraEnsamble.Calcular(Esperanza, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

    private static ResultadoCalculo CalculoConFaltantes() =>
        CalculadoraEnsamble.Calcular(ParqueCentral.Id, EnsamblePos1052.Entrada(ParqueCentral.Existencias));

    private static ResultadoCalculo CalculoDescuadrado() =>
        CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(80030, 7)],
            new Dictionary<int, FormulacionArticulo> { [80030] = Formula(Insumo(80031, "insumo", 1.00000m, 1.00000m)) },
            new Dictionary<int, ArticuloCatalogo> { [80030] = Articulo(80030, "Plato") },
            Existencias((80031, 5.00000m))));

    private static EnsamblePos Borrador(bool renglon = true, int? destino = Gth, bool motivo = true, int? responsable = Responsable)
    {
        var doc = EnsamblePos.Crear(Esperanza, Cajero, Lunes9);
        doc.CambiarEncabezado(motivo ? Motivo.De(43) : null, "Refacción", destino.HasValue ? new BodegaDestino(destino.Value) : null);
        if (renglon)
            doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha);
        doc.AsignarResponsable(responsable);
        return doc;
    }

    private static EnsamblePos EnRevision()
    {
        var doc = Borrador();
        doc.EnviarARevision(CalculoAplicable(), Cajero, 7, Lunes9, HoraLimite);
        return doc;
    }

    private static readonly MovimientosAplicados Movimientos = new(1, 2, 3, 4, 5, 6);

    #region Enviar a revisión

    [Fact]
    public void Enviar_pasa_a_EnRevision_y_registra_quien_envio_y_cuando()
    {
        var doc = Borrador();

        doc.EnviarARevision(CalculoAplicable(), Cajero, 7, Lunes9, HoraLimite);

        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
        doc.IdUsuarioEnvio.ShouldBe(Cajero);
        doc.IdUsuarioMix4Envio.ShouldBe(7);
        doc.FechaEnvio.ShouldBe(Lunes9);
        doc.IdUsuarioRevision.ShouldBeNull();
        doc.FechaRevision.ShouldBeNull();
    }

    [Fact]
    public void El_plazo_vence_a_la_hora_limite_del_dia_siguiente_al_envio()
    {
        var porLaManana = Borrador();
        var porLaNoche = Borrador();

        porLaManana.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite);
        porLaNoche.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes23, HoraLimite);

        porLaManana.FechaProximoIntento.ShouldBe(Martes18);
        porLaNoche.FechaProximoIntento.ShouldBe(Martes18);
    }

    [Fact]
    public void La_hora_limite_es_configurable()
    {
        var doc = Borrador();

        doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, new TimeOnly(7, 30));

        doc.FechaProximoIntento.ShouldBe(new DateTime(2026, 11, 24, 7, 30, 0));
    }

    [Fact]
    public void Enviar_con_faltantes_de_existencia_procede()
    {
        var doc = Borrador();

        Should.NotThrow(() => doc.EnviarARevision(CalculoConFaltantes(), Cajero, null, Lunes9, HoraLimite));

        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
    }

    [Fact]
    public void Enviar_sin_renglones_se_rechaza()
    {
        var doc = Borrador(renglon: false);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite));

        ex.Message.ShouldContain("renglones");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Enviar_sin_destino_se_rechaza()
    {
        var doc = Borrador(destino: null);

        Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite));

        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Enviar_sin_motivo_se_rechaza()
    {
        var doc = Borrador(motivo: false);

        Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite));

        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Enviar_sin_responsable_se_rechaza()
    {
        var doc = Borrador(responsable: null);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite));

        ex.Message.ShouldBe("Debe indicar el responsable para enviar a revisión.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Enviar_con_descuadre_se_rechaza_aunque_la_existencia_no_se_exija()
    {
        var doc = Borrador();

        var ex = Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoDescuadrado(), Cajero, null, Lunes9, HoraLimite));

        ex.Message.ShouldContain("el costo formulado no cuadra con las materias primas");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Enviar_un_ensamble_que_ya_esta_en_revision_se_rechaza()
    {
        var doc = EnRevision();

        var ex = Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite));

        ex.Message.ShouldBe("El ensamble ya está en revisión.");
    }

    [Fact]
    public void Enviar_un_ensamble_aplicado_se_rechaza()
    {
        var doc = EnRevision();
        doc.Aplicar(CalculoAplicable(), Movimientos, Martes18, Responsable, Revisor);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite));

        ex.Message.ShouldBe("El ensamble ya fue aplicado.");
    }

    [Fact]
    public void Enviar_un_ensamble_eliminado_se_rechaza()
    {
        var doc = Borrador();
        doc.Eliminar(Lunes9, null);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.EnviarARevision(CalculoAplicable(), Cajero, null, Lunes9, HoraLimite));

        ex.Message.ShouldContain("eliminado");
    }

    #endregion

    #region Bloqueo en revisión

    [Fact]
    public void En_revision_no_se_puede_editar_ni_cambiar_el_responsable_ni_eliminar()
    {
        var doc = EnRevision();
        const string mensaje = "El ensamble está en revisión y no se puede modificar.";

        Should.Throw<ReglaNegocioException>(() => doc.CambiarEncabezado(Motivo.De(43), "otro", new BodegaDestino(Gth))).Message.ShouldBe(mensaje);
        Should.Throw<ReglaNegocioException>(() => doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha)).Message.ShouldBe(mensaje);
        Should.Throw<ReglaNegocioException>(() => doc.EditarRenglon(1, new Cantidad(2), [], Configuraciones.PolloALaPlancha)).Message.ShouldBe(mensaje);
        Should.Throw<ReglaNegocioException>(() => doc.EliminarRenglon(1)).Message.ShouldBe(mensaje);
        Should.Throw<ReglaNegocioException>(() => doc.AsignarResponsable(98004)).Message.ShouldBe(mensaje);
        Should.Throw<ReglaNegocioException>(() => doc.AsignarResponsable(null)).Message.ShouldBe(mensaje);
        Should.Throw<ReglaNegocioException>(() => doc.Eliminar(Lunes23, null)).Message.ShouldBe(mensaje);

        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
        doc.Debaja.ShouldBeNull();
        doc.IdResponsable.ShouldBe(Responsable);
    }

    #endregion

    #region Rechazar

    [Fact]
    public void Rechazar_vuelve_a_borrador_y_guarda_quien_cuando_y_el_motivo()
    {
        var doc = EnRevision();

        doc.Rechazar("  Faltan las bebidas  ", Revisor, 9, Martes18.AddHours(-3));

        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        doc.IdUsuarioRevision.ShouldBe(Revisor);
        doc.IdUsuarioMix4Revision.ShouldBe(9);
        doc.FechaRevision.ShouldBe(Martes18.AddHours(-3));
        doc.MotivoRechazo.ShouldBe("Faltan las bebidas");
        doc.FechaProximoIntento.ShouldBeNull();
        doc.AplicadoAutomatico.ShouldBeFalse();
    }

    [Fact]
    public void Rechazar_conserva_quien_envio_y_cuando()
    {
        var doc = EnRevision();

        doc.Rechazar("Faltan las bebidas", Revisor, null, Martes18);

        doc.IdUsuarioEnvio.ShouldBe(Cajero);
        doc.FechaEnvio.ShouldBe(Lunes9);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rechazar_exige_un_motivo(string? motivo)
    {
        var doc = EnRevision();

        var ex = Should.Throw<ReglaNegocioException>(() => doc.Rechazar(motivo!, Revisor, null, Martes18));

        ex.Message.ShouldBe("Debe indicar el motivo del rechazo.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
    }

    [Fact]
    public void Rechazar_acepta_500_caracteres_y_rechaza_501()
    {
        var doc = EnRevision();

        Should.Throw<ReglaNegocioException>(() => doc.Rechazar(new string('x', 501), Revisor, null, Martes18))
            .Message.ShouldBe("El motivo del rechazo no puede tener más de 500 caracteres.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);

        doc.Rechazar(new string('x', 500), Revisor, null, Martes18);

        doc.MotivoRechazo!.Length.ShouldBe(500);
    }

    [Fact]
    public void Rechazar_un_borrador_o_un_aplicado_se_rechaza()
    {
        var borrador = Borrador();
        var aplicado = EnRevision();
        aplicado.Aplicar(CalculoAplicable(), Movimientos, Martes18, Responsable, Revisor);

        Should.Throw<ReglaNegocioException>(() => borrador.Rechazar("x", Revisor, null, Martes18))
            .Message.ShouldBe("El ensamble no está en revisión.");
        Should.Throw<ReglaNegocioException>(() => aplicado.Rechazar("x", Revisor, null, Martes18))
            .Message.ShouldBe("El ensamble no está en revisión.");
    }

    [Fact]
    public void Quien_creo_el_ensamble_no_puede_rechazarlo_aunque_cambien_las_mayusculas()
    {
        var doc = EnRevision();

        var ex = Should.Throw<ReglaNegocioException>(() => doc.Rechazar("x", Cajero.ToUpperInvariant(), null, Martes18));

        ex.Message.ShouldBe("Quien creó el ensamble no puede validarlo ni rechazarlo.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
    }

    [Fact]
    public void Reenviar_despues_de_un_rechazo_limpia_la_revision_y_cuenta_el_plazo_desde_el_nuevo_envio()
    {
        var doc = EnRevision();
        doc.Rechazar("Faltan las bebidas", Revisor, 9, Martes18.AddHours(-3));
        var nuevoEnvio = new DateTime(2026, 11, 24, 20, 0, 0);

        doc.EnviarARevision(CalculoAplicable(), Cajero, null, nuevoEnvio, HoraLimite);

        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
        doc.MotivoRechazo.ShouldBeNull();
        doc.IdUsuarioRevision.ShouldBeNull();
        doc.IdUsuarioMix4Revision.ShouldBeNull();
        doc.FechaRevision.ShouldBeNull();
        doc.FechaEnvio.ShouldBe(nuevoEnvio);
        doc.FechaProximoIntento.ShouldBe(new DateTime(2026, 11, 25, 18, 0, 0));
    }

    [Fact]
    public void Tras_un_rechazo_el_borrador_vuelve_a_poder_editarse()
    {
        var doc = EnRevision();
        doc.Rechazar("Cambie la cantidad", Revisor, null, Martes18);

        Should.NotThrow(() => doc.CambiarEncabezado(Motivo.De(43), "Corregido", new BodegaDestino(Gth)));
        Should.NotThrow(() => doc.AsignarResponsable(98004));
    }

    #endregion

    #region Aplicar desde revisión

    [Fact]
    public void Aplicar_por_un_revisor_guarda_quien_valido_y_cuando_y_no_es_automatico()
    {
        var doc = EnRevision();

        doc.Aplicar(CalculoAplicable(), Movimientos, Martes18, Responsable, Revisor, idUsuarioMix4Revision: 9);

        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
        doc.IdUsuarioRevision.ShouldBe(Revisor);
        doc.IdUsuarioMix4Revision.ShouldBe(9);
        doc.FechaRevision.ShouldBe(Martes18);
        doc.FechaAplicado.ShouldBe(Martes18);
        doc.AplicadoAutomatico.ShouldBeFalse();
        doc.FechaProximoIntento.ShouldBeNull();
        doc.IdMovimientoMotivo.ShouldBe(6);
    }

    [Fact]
    public void Aplicar_automaticamente_queda_marcado_y_a_nombre_del_usuario_de_sistema()
    {
        var doc = EnRevision();

        doc.Aplicar(CalculoAplicable(), Movimientos, Martes18, Responsable, Sistema, automatico: true);

        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
        doc.AplicadoAutomatico.ShouldBeTrue();
        doc.IdUsuarioRevision.ShouldBe(Sistema);
        doc.FechaRevision.ShouldBe(Martes18);
    }

    [Fact]
    public void Aplicar_exige_que_este_en_revision()
    {
        var doc = Borrador();

        var ex = Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(CalculoAplicable(), Movimientos, Martes18, Responsable, Revisor));

        ex.Message.ShouldBe("El ensamble no está en revisión: debe enviarse a revisión antes de aplicarse.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        doc.FechaAplicado.ShouldBeNull();
    }

    [Fact]
    public void Quien_creo_el_ensamble_no_puede_validarlo()
    {
        var doc = EnRevision();

        var ex = Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(CalculoAplicable(), Movimientos, Martes18, Responsable, Cajero));

        ex.Message.ShouldBe("Quien creó el ensamble no puede validarlo ni rechazarlo.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
        doc.IdEgreso.ShouldBeNull();
    }

    [Fact]
    public void Aplicar_con_faltantes_desde_revision_lanza_y_sigue_en_revision()
    {
        var doc = EnRevision();

        Should.Throw<FaltanteExistenciasException>(() =>
            doc.Aplicar(CalculoConFaltantes(), Movimientos, Martes18, Responsable, Revisor));

        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
        doc.IdEgreso.ShouldBeNull();
    }

    #endregion

    #region Reintento de la auto-aplicación

    [Fact]
    public void Posponer_mueve_el_intento_a_la_hora_limite_del_dia_siguiente()
    {
        var doc = EnRevision();

        doc.PosponerAutoAplicacion(Martes18.AddMinutes(5), HoraLimite);

        doc.FechaProximoIntento.ShouldBe(new DateTime(2026, 11, 25, 18, 0, 0));
        doc.Estado.ShouldBe(EstadoEnsamblePos.EnRevision);
    }

    [Fact]
    public void Posponer_solo_aplica_a_un_ensamble_en_revision()
    {
        var doc = Borrador();

        Should.Throw<ReglaNegocioException>(() => doc.PosponerAutoAplicacion(Martes18, HoraLimite))
            .Message.ShouldBe("El ensamble no está en revisión.");
    }

    #endregion
}
