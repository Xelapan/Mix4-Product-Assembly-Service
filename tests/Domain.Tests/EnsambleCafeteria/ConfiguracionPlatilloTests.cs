using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class ConfiguracionPlatilloTests
{
    [Fact]
    public void EsPlatoFuerte_ConFormulaYAlMenosUnTipo_DevuelveTrue()
    {
        var opciones = new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["G1"] = new HashSet<int> { 6469 }
        };
        var config = new ConfiguracionPlatillo(15709, true, opciones);

        config.EsPlatoFuerte.ShouldBeTrue();
    }

    [Fact]
    public void EsPlatoFuerte_SinFormulaAutorizada_DevuelveFalse()
    {
        var opciones = new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["G1"] = new HashSet<int> { 6469 }
        };
        var config = new ConfiguracionPlatillo(15709, false, opciones);

        config.EsPlatoFuerte.ShouldBeFalse();
    }

    [Fact]
    public void EsPlatoFuerte_SinTiposDeOpcion_DevuelveFalse()
    {
        var config = new ConfiguracionPlatillo(15709, true, new Dictionary<string, IReadOnlySet<int>>());

        config.EsPlatoFuerte.ShouldBeFalse();
    }

    [Fact]
    public void PermiteOpcion_ArticuloConfiguradoEnTipo_DevuelveTrue_CaseInsensitive()
    {
        var opciones = new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["BEBIDA"] = new HashSet<int> { 6584, 18182 }
        };
        var config = new ConfiguracionPlatillo(15709, true, opciones);

        config.PermiteOpcion("bebida", 18182).ShouldBeTrue();
        config.PermiteOpcion("BEBIDA", 6584).ShouldBeTrue();
    }

    [Fact]
    public void PermiteOpcion_ArticuloNoConfiguradoEnTipo_DevuelveFalse()
    {
        var opciones = new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["BEBIDA"] = new HashSet<int> { 6584 }
        };
        var config = new ConfiguracionPlatillo(15709, true, opciones);

        config.PermiteOpcion("BEBIDA", 9999).ShouldBeFalse();
    }

    [Fact]
    public void PermiteOpcion_TipoNoConfigurado_DevuelveFalse()
    {
        var opciones = new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase)
        {
            ["BEBIDA"] = new HashSet<int> { 6584 }
        };
        var config = new ConfiguracionPlatillo(15709, true, opciones);

        config.PermiteOpcion("GUARNICION", 6584).ShouldBeFalse();
    }
}
