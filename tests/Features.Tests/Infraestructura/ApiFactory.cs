using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;

namespace Features.Tests.Infraestructura;

/// <param name="fixture">Base de datos del contenedor.</param>
/// <param name="entidades">
/// Claves de origen, destinos y motivos de la prueba. Sin valor se usa la configuración por defecto de las pruebas
/// (origen 4 y 5; destinos 4, 5, 19 y 13).
/// </param>
public class ApiFactory(BaseDatosFixture fixture, IReadOnlyDictionary<string, string?>? entidades = null)
    : WebApplicationFactory<Program>
{
    private static readonly IReadOnlyDictionary<string, string?> EntidadesPorDefecto = new Dictionary<string, string?>
    {
        ["Origen:TiposEntidad:0"] = "4",
        ["Origen:TiposEntidad:1"] = "5",
        ["Destinos:TiposEntidad:0"] = "4",
        ["Destinos:TiposEntidad:1"] = "5",
        ["Destinos:TiposEntidad:2"] = "19",
        ["Destinos:TiposEntidad:3"] = "13"
    };

    public BaseDatosFixture Fixture { get; } = fixture;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Las listas de la configuración local se mezclarían por índice con las de la prueba y falsearían el resultado.
            if (entidades is not null)
                config.Sources.OfType<JsonConfigurationSource>().ToList().ForEach(f => config.Sources.Remove(f));

            var valores = new Dictionary<string, string?>
            {
                ["ConnectionStrings:Mix"] = Fixture.ConnectionString,
                ["Jwt:Key"] = TokenPruebas.ClavePrueba,
                ["Jwt:Issuer"] = TokenPruebas.Issuer,
                ["Jwt:Audience"] = TokenPruebas.Audience,
                ["MediatR:LicenseKey"] = "test-license-key",
                // La auto-aplicación se prueba llamando al ciclo; el hilo de fondo no corre en las demás pruebas.
                ["EnsamblePos:AutoAplicacion:Habilitada"] = "false",
                ["EnsamblePos:UsuarioSistema"] = TokenPruebas.UsuarioSistemaId
            };
            foreach (var par in entidades ?? EntidadesPorDefecto)
                valores[par.Key] = par.Value;
            config.AddInMemoryCollection(valores);
        });
    }
}
