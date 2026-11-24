using AutoMapper;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarEnsamblesPos;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;
using Xunit;

namespace Features.Tests.Perfiles;

/// <summary>
/// Perfiles de AutoMapper de las consultas: cada uno debe tener todos los miembros
/// de destino mapeados o ignorados explícitamente.
/// </summary>
public class PerfilesConsultasTests
{
    [Fact]
    public void ListarEnsamblesPosProfile_EsValido()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ListarEnsamblesPosProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void ObtenerDetalleProfile_EsValido()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<ObtenerDetalleProfile>());
        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void MateriasPrimasDescargadasProfile_EsValido()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MateriasPrimasDescargadasProfile>());
        config.AssertConfigurationIsValid();
    }
}
