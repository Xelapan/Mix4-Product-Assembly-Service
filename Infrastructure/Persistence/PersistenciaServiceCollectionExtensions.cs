using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

public static class PersistenciaServiceCollectionExtensions
{
    /// <summary>
    /// Registra el <see cref="EnsambleCafDbContext"/> (cadena <c>ConnectionStrings:Mix</c>, nivel de compatibilidad
    /// <c>Persistencia:CompatibilityLevel</c>, 130 por defecto: <c>Contains</c> se traduce con OPENJSON), los adaptadores
    /// de persistencia y el servicio de cálculo, todos <c>Scoped</c>.
    /// </summary>
    public static IServiceCollection AddPersistencia(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<EnsambleCafDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Mix"),
                sql =>
                {
                    sql.UseCompatibilityLevel(configuration.GetValue("Persistencia:CompatibilityLevel", 130));
                    sql.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
                }));

        services.AddScoped<IFormulaciones, Formulaciones>();
        services.AddScoped<ICatalogoArticulos, CatalogoArticulos>();
        services.AddScoped<IExistencias, Existencias>();
        services.AddScoped<IAbastecimientoPanaderia, AbastecimientoPanaderia>();
        services.AddScoped<IConfiguracionOpciones, ConfiguracionOpciones>();
        services.AddScoped<IResponsables, Responsables>();
        services.AddScoped<ServicioCalculoEnsamble>();

        // El servicio con existencias bloqueadas (UPDLOCK, HOLDLOCK) se registra con clave para que la vista previa,
        // que no debe bloquear, siga usando el servicio sin clave.
        services.AddScoped<ExistenciasConBloqueo>();
        services.AddScoped<IMovimientosInventario, MovimientosInventario>();
        services.AddKeyedScoped<ServicioCalculoEnsamble>("aplicar", (sp, _) => new ServicioCalculoEnsamble(
            sp.GetRequiredService<IFormulaciones>(),
            sp.GetRequiredService<ICatalogoArticulos>(),
            sp.GetRequiredService<ExistenciasConBloqueo>(),
            sp.GetRequiredService<IAbastecimientoPanaderia>()));

        return services;
    }
}
