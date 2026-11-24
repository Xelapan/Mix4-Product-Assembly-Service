using Domain.Tests.Datos;
using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class EliminarTests
{
    private static readonly DateTime FechaEnsamblePos = new(2026, 10, 26, 12, 40, 0);
    private static readonly DateTime FechaBaja = new(2026, 10, 27, 10, 15, 0);
    private const string UsuarioFijo = "87101adf-e0c5-485c-be10-6255c1baac75";
    private const int Esperanza = 59, Gth = 70373;

    private static EnsamblePos CrearBorradorConRenglon()
    {
        var doc = EnsamblePos.Crear(Esperanza, UsuarioFijo, FechaEnsamblePos);
        doc.CambiarEncabezado(Motivo.De(43), "Almuerzo personal", new BodegaDestino(Gth));
        doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(2), [], Configuraciones.PolloALaPlancha);
        return doc;
    }

    [Fact]
    public void Eliminar_BorradorActivo_ConUsuario_AsignaDebajaYUsuario_EsActivoFalse_ConservaEstadoYRenglones()
    {
        var doc = CrearBorradorConRenglon();
        var idRenglonOriginal = doc.Renglones[0].IdRenglon;

        doc.EsActivo.ShouldBeTrue();
        doc.Eliminar(FechaBaja, 3096);

        doc.Debaja.ShouldBe(FechaBaja);
        doc.IdUsuarioBajaMix4.ShouldBe(3096);
        doc.EsActivo.ShouldBeFalse();
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].IdRenglon.ShouldBe(idRenglonOriginal);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(2m);
    }

    [Fact]
    public void Eliminar_BorradorActivo_ConUsuarioNull_GuardaNullEnIdUsuarioBajaMix4()
    {
        var doc = CrearBorradorConRenglon();

        doc.Eliminar(FechaBaja, null);

        doc.Debaja.ShouldBe(FechaBaja);
        doc.IdUsuarioBajaMix4.ShouldBeNull();
        doc.EsActivo.ShouldBeFalse();
    }

    [Fact]
    public void Eliminar_EnsamblePosAplicado_LanzaReglaNegocioException_YNoCambiaDebaja()
    {
        var doc = CrearBorradorConRenglon();
        var calculo = CalculadoraEnsamble.Calcular(Esperanza, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));
        doc.EnviarYAplicar(calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaEnsamblePos.AddHours(1), idResponsable: 98001);

        var ex = Should.Throw<ReglaNegocioException>(() => doc.Eliminar(FechaBaja, 3096));
        ex.Message.ShouldContain("ya fue aplicado");
        doc.Debaja.ShouldBeNull();
        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
    }

    [Fact]
    public void Eliminar_EnsamblePosYaEliminado_LanzaReglaNegocioException_YConservaPrimeraFecha()
    {
        var doc = CrearBorradorConRenglon();
        doc.Eliminar(FechaBaja, 3096);

        var fechaSegunda = FechaBaja.AddDays(1);
        var ex = Should.Throw<ReglaNegocioException>(() => doc.Eliminar(fechaSegunda, 9999));
        ex.Message.ShouldBe("El ensamble ya fue eliminado.");
        doc.Debaja.ShouldBe(FechaBaja);
        doc.IdUsuarioBajaMix4.ShouldBe(3096);
    }

    [Fact]
    public void CambiarEncabezado_EnsamblePosEliminado_LanzaReglaNegocioException()
    {
        var doc = CrearBorradorConRenglon();
        doc.Eliminar(FechaBaja, 3096);

        Should.Throw<ReglaNegocioException>(() =>
            doc.CambiarEncabezado(Motivo.De(46), "Nueva obs", new BodegaDestino(Gth)));
    }

    [Fact]
    public void AgregarRenglon_EnsamblePosEliminado_LanzaReglaNegocioException()
    {
        var doc = CrearBorradorConRenglon();
        doc.Eliminar(FechaBaja, 3096);

        Should.Throw<ReglaNegocioException>(() =>
            doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha));
    }

    [Fact]
    public void EditarRenglon_EnsamblePosEliminado_LanzaReglaNegocioException()
    {
        var doc = CrearBorradorConRenglon();
        var idRenglon = doc.Renglones[0].IdRenglon;
        doc.Eliminar(FechaBaja, 3096);

        Should.Throw<ReglaNegocioException>(() =>
            doc.EditarRenglon(idRenglon, new Cantidad(5), [], Configuraciones.PolloALaPlancha));
    }

    [Fact]
    public void EliminarRenglon_EnsamblePosEliminado_LanzaReglaNegocioException()
    {
        var doc = CrearBorradorConRenglon();
        var idRenglon = doc.Renglones[0].IdRenglon;
        doc.Eliminar(FechaBaja, 3096);

        Should.Throw<ReglaNegocioException>(() =>
            doc.EliminarRenglon(idRenglon));
    }

    [Fact]
    public void Aplicar_EnsamblePosEliminado_LanzaReglaNegocioException()
    {
        var doc = CrearBorradorConRenglon();
        var calculo = CalculadoraEnsamble.Calcular(Esperanza, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));
        doc.Eliminar(FechaBaja, 3096);

        Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), FechaBaja.AddHours(1), idResponsable: 98001, idUsuarioRevision: Usuarios.Revisor));
    }
}
