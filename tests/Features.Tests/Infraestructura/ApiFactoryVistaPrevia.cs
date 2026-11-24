using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using mix4_product_assembly_service.Domain.Puertos;

namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="ApiFactory"/> con las lecturas de MIX3 reemplazadas por los dobles del ensamble 1053
/// (formulaciones, catálogo, existencias y configuración de opciones). Ensamble, renglones y seguridad
/// siguen yendo a la base real del contenedor.
/// </summary>
public class ApiFactoryVistaPrevia(BaseDatosFixture fixture) : ApiFactory(fixture)
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Scoped<IFormulaciones, FormulacionesDoble>());
            services.Replace(ServiceDescriptor.Scoped<ICatalogoArticulos, CatalogoArticulosDoble>());
            services.Replace(ServiceDescriptor.Scoped<IExistencias, ExistenciasDoble>());
            services.Replace(ServiceDescriptor.Scoped<IConfiguracionOpciones, ConfiguracionOpcionesDoble>());
        });
    }
}
