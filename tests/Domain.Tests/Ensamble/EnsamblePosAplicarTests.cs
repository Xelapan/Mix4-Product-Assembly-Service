using Domain.Tests.Datos;
using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;

namespace Domain.Tests.Ensamble;

/// <summary>Aplicar exige motivo y guarda el número del movimiento del motivo.</summary>
public class EnsamblePosAplicarTests
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime FechaAplicacion = new(2026, 10, 27, 12, 30, 0);

    private static readonly ResultadoCalculo Calculo = CalculadoraEnsamble.Calcular(Esperanza,
        EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

    private static EnsamblePos ConRenglon(Motivo? motivo)
    {
        var doc = EnsamblePos.Crear(Esperanza, "87101adf-e0c5-485c-be10-6255c1baac75", new DateTime(2026, 10, 26, 12, 40, 0));
        doc.CambiarEncabezado(motivo, "texto", new BodegaDestino(Gth));
        doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha);
        return doc;
    }

    [Fact]
    public void Sin_motivo_se_rechaza_y_el_ensamble_sigue_en_borrador()
    {
        var doc = ConRenglon(motivo: null);

        var ex = Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(Calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001, idUsuarioRevision: Usuarios.Revisor));

        ex.Message.ShouldBe("Debe elegir el motivo para aplicar.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        doc.IdMovimientoMotivo.ShouldBeNull();
    }

    [Fact]
    public void Con_motivo_guarda_el_movimiento_del_motivo()
    {
        var doc = ConRenglon(Motivo.De(43));

        doc.EnviarYAplicar(Calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001);

        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
        doc.IdMovimientoMotivo.ShouldBe(6);
        doc.IdEntrega.ShouldBe(5);
    }

    [Fact]
    public void Un_borrador_no_tiene_responsable_ni_movimiento_del_motivo()
    {
        var doc = ConRenglon(Motivo.De(43));

        doc.IdResponsable.ShouldBeNull();
        doc.IdMovimientoMotivo.ShouldBeNull();
    }

    [Fact]
    public void Los_movimientos_aplicados_traen_el_id_del_motivo()
    {
        new MovimientosAplicados(1, 2, 3, 4, 5, 6).IdMovimientoMotivo.ShouldBe(6);
    }

    [Fact]
    public void Sin_responsable_se_rechaza_y_el_ensamble_sigue_en_borrador()
    {
        var doc = ConRenglon(Motivo.De(43));

        var ex = Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(Calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: null, idUsuarioRevision: Usuarios.Revisor));

        ex.Message.ShouldBe("Debe indicar el responsable para aplicar.");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        doc.IdResponsable.ShouldBeNull();
    }

    [Fact]
    public void Con_responsable_guarda_su_id_de_entidad()
    {
        var doc = ConRenglon(Motivo.De(43));

        doc.EnviarYAplicar(Calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaAplicacion, idResponsable: 98001);

        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
        doc.IdResponsable.ShouldBe(98001);
    }}
