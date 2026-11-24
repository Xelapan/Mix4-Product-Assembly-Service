using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class FirmaRenglonTests
{
    [Fact]
    public void De_OrdenaOpcionesPorIdOpcionTipoOrdinal()
    {
        var opciones = new[]
        {
            new OpcionElegida("G1", 6469),
            new OpcionElegida("BEB", 18182),
            new OpcionElegida("PAN", 6545)
        };

        var firma = FirmaRenglon.De(15709, opciones);

        firma.Valor.ShouldBe("15709|18182,6469,6545");
    }

    [Fact]
    public void De_OrdenDeCapturaNoCambiaLaFirma()
    {
        var opciones1 = new[] { new OpcionElegida("G1", 6469), new OpcionElegida("BEB", 18182) };
        var opciones2 = new[] { new OpcionElegida("BEB", 18182), new OpcionElegida("G1", 6469) };

        var firma1 = FirmaRenglon.De(15709, opciones1);
        var firma2 = FirmaRenglon.De(15709, opciones2);

        firma1.Valor.ShouldBe(firma2.Valor);
    }

    [Fact]
    public void De_SinOpciones_GeneraFirmaConPipeAlFinal()
    {
        var firma = FirmaRenglon.De(15709, Array.Empty<OpcionElegida>());

        firma.Valor.ShouldBe("15709|");
    }

    [Fact]
    public void De_OpcionesEnTiposIntercambiados_GeneranFirmasDistintas()
    {
        var r1 = new[] { new OpcionElegida("G1", 6469), new OpcionElegida("G2", 18182) };
        var r2 = new[] { new OpcionElegida("G1", 18182), new OpcionElegida("G2", 6469) };

        var firma1 = FirmaRenglon.De(6508, r1);
        var firma2 = FirmaRenglon.De(6508, r2);

        firma1.Valor.ShouldNotBe(firma2.Valor);
    }

    [Fact]
    public void De_Supera400Caracteres_LanzaExcepcion()
    {
        var opciones = Enumerable.Range(1, 100)
            .Select(i => new OpcionElegida($"TIPO_{i:D3}", 100000 + i))
            .ToList();

        Should.Throw<ReglaNegocioException>(() => FirmaRenglon.De(15709, opciones));
    }
}
