using Domain.Tests.Datos;
using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class AsignarResponsableTests
{
    private static readonly DateTime Fecha = new(2026, 11, 19, 9, 0, 0);
    private const string Usuario = "87101adf-e0c5-485c-be10-6255c1baac75";

    private static EnsamblePos BorradorListo()
    {
        var doc = EnsamblePos.Crear(59, Usuario, Fecha);
        doc.CambiarEncabezado(Motivo.De(43), "Refacción", new BodegaDestino(70373));
        doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha);
        return doc;
    }

    [Fact]
    public void Un_borrador_nace_sin_responsable()
    {
        var doc = BorradorListo();

        doc.IdResponsable.ShouldBeNull();
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Al_aplicar_asigna_el_responsable_obligatorio()
    {
        var doc = BorradorListo();
        var calculo = CalculadoraEnsamble.Calcular(59, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

        doc.Aplicar(calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), Fecha.AddHours(1), 98001, Usuario);

        doc.IdResponsable.ShouldBe(98001);
        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
    }

    [Fact]
    public void Aplicar_sin_responsable_lanza_ReglaNegocioException()
    {
        var doc = BorradorListo();
        var calculo = CalculadoraEnsamble.Calcular(59, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

        Should.Throw<ReglaNegocioException>(() =>
            doc.Aplicar(calculo, new MovimientosAplicados(1, 2, 3, 4, 5, 6), Fecha.AddHours(1), null, Usuario));
    }
}
