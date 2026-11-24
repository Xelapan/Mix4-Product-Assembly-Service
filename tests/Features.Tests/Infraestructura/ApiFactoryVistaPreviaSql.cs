using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="ApiFactory"/> con el adaptador real de fórmulas (contra el <c>Pro_ObtenerFormulacion</c> de pruebas de
/// <see cref="BaseDatosFormulacionesFixture"/>), los dobles del 1053 para catálogo, existencias y opciones, y un
/// <see cref="SqlCapturado"/> que cuenta los comandos que EF envía a SQL Server.
/// </summary>
internal sealed class ApiFactoryVistaPreviaSql(BaseDatosFormulacionesFixture fixture) : ApiFactory(fixture)
{
    public SqlCapturado Sql { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Scoped<ICatalogoArticulos, CatalogoArticulosDoble>());
            services.Replace(ServiceDescriptor.Scoped<IExistencias, ExistenciasDoble>());
            services.Replace(ServiceDescriptor.Scoped<IConfiguracionOpciones, ConfiguracionOpcionesDoble>());
            services.ConfigureDbContext<EnsambleCafDbContext>(options => options.AddInterceptors(Sql));
        });
    }
}
