using AutoMapper;
using mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;
using mix4_product_assembly_service.Features.Catalogos.ObtenerMotivos;
using mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;
using mix4_product_assembly_service.Features.Catalogos.ObtenerPlatosFuertes;
using Xunit;

namespace Features.Tests.Perfiles;

public class PerfilesAutoMapperTests
{
    [Fact]
    public void BodegaProfile_EsValido()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<BodegaProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void MotivoProfile_EsValido()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MotivoProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void PlatoFuerteProfile_EsValido()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<PlatoFuerteProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void OpcionesPlatilloProfile_EsValido()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<OpcionesPlatilloProfile>());
        config.AssertConfigurationIsValid();
    }
}
