using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="ApiFactoryAplicar"/>: además de los dobles de fórmulas y catálogo del 1052, reemplaza el
/// <see cref="TimeProvider"/> por <see cref="RelojFijo"/> del 26/10/2026 12:40 de Guatemala (18:40 UTC), de modo que el
/// 1052 se aplique con esa fecha y las pruebas de consulta no dependan del día en que corren. Registra también un
/// <see cref="SqlCapturado"/> para inspeccionar el SQL que genera EF.
/// </summary>
internal sealed class ApiFactoryConsultas(BaseDatos004Fixture fixture) : ApiFactoryAplicar(fixture)
{
    /// <summary>Instante fijo: 26/10/2026 12:40 en Guatemala (UTC-6 todo el año) = 18:40 UTC.</summary>
    public static readonly DateTimeOffset InstanteFijoUtc = new(2026, 10, 26, 18, 40, 0, TimeSpan.Zero);

    /// <summary>Comandos SQL que EF ejecutó desde la última llamada a <see cref="SqlCapturado.Limpiar"/>.</summary>
    public SqlCapturado Sql { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new RelojFijo(InstanteFijoUtc)));
            services.ConfigureDbContext<EnsambleCafDbContext>(options => options.AddInterceptors(Sql));
        });
    }
}
