using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Puertos;

namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="ApiFactory"/>: reemplaza solo <see cref="IFormulaciones"/> y
/// <see cref="ICatalogoArticulos"/> por los dobles del 1052 (el SP <c>Pro_ObtenerFormulacion</c> no existe en el
/// contenedor). Las existencias (con bloqueo) y todas las escrituras son reales. Los reemplazos opcionales sustituyen la
/// fórmula o el catálogo de artículos concretos para los casos de error de configuración y descuadre.
/// </summary>
internal class ApiFactoryAplicar(
    BaseDatos004Fixture fixture,
    IReadOnlyDictionary<int, FormulacionArticulo>? reemplazosFormulas = null,
    IReadOnlyDictionary<int, ArticuloCatalogo>? reemplazosCatalogo = null,
    IReadOnlyDictionary<string, string?>? entidades = null) : ApiFactory(fixture, entidades)
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Scoped<IFormulaciones>(_ => new FormulacionesDoble1052(reemplazosFormulas)));
            services.Replace(ServiceDescriptor.Scoped<ICatalogoArticulos>(_ => new CatalogoArticulosDoble1052(reemplazosCatalogo)));
        });
    }
}
