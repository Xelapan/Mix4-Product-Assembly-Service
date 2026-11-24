using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="TimeProvider"/> que las pruebas mueven: el reloj de Guatemala de la aplicación lo lee de aquí, así que se puede
/// probar el vencimiento de las 18:00 sin esperar al día siguiente.
/// </summary>
internal sealed class RelojAjustable(DateTime guatemala) : TimeProvider
{
    private DateTimeOffset _instante = Convertir(guatemala);

    /// <summary>Hora local de Guatemala (UTC-6 todo el año) a UTC.</summary>
    private static DateTimeOffset Convertir(DateTime guatemala) => new(guatemala.AddHours(6), TimeSpan.Zero);

    public void FijarEnGuatemala(DateTime guatemala) => _instante = Convertir(guatemala);

    public override DateTimeOffset GetUtcNow() => _instante;
}

/// <summary>
/// <see cref="ApiFactoryAplicar"/> con el reloj ajustable y, opcionalmente, claves de configuración extra (hora límite, auto-aplicación
/// habilitada, intervalo). Sirve para las pruebas del plazo y de la auto-aplicación.
/// </summary>
internal sealed class ApiFactoryReloj(
    BaseDatos004Fixture fixture,
    RelojAjustable reloj,
    IReadOnlyDictionary<string, string?>? configuracion = null,
    IReadOnlyDictionary<string, string?>? entidades = null) : ApiFactoryAplicar(fixture, entidades: entidades)
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        if (configuracion is not null)
            builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(configuracion));

        builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(reloj)));
    }
}
