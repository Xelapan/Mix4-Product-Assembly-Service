using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using mix4_product_assembly_service.Common.Pipelines;
using mix4_product_assembly_service.Domain.Model;

namespace mix4_product_assembly_service.Common.Discovery;

public static class FeatureDiscoveryExtensions
{
    public static IServiceCollection AddVerticalSlices(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        var currentAssembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(currentAssembly);
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(TransactionBehavior<,>));

            if (configuration != null)
            {
                var licenseKey = configuration["MediatR:LicenseKey"];
                if (!string.IsNullOrWhiteSpace(licenseKey))
                {
                    cfg.LicenseKey = licenseKey;
                }
            }
        });

        services.AddValidatorsFromAssembly(currentAssembly, includeInternalTypes: true);
        services.AddAutoMapper(currentAssembly);
        return services;
    }

    public static WebApplication MapVerticalSliceEndpoints(
        this WebApplication app)
    {
        var currentAssembly = Assembly.GetExecutingAssembly();

        var featureModules = currentAssembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IFeatureModule).IsAssignableFrom(t))
            .Select(Activator.CreateInstance)
            .Cast<IFeatureModule>();

        var apiGroup = app.MapGroup("/api/ensambles")
            .WithTags("Ensamble API")
            .RequireAuthorization();

        foreach (var module in featureModules)
        {
            module.MapRoutes(apiGroup);
        }

        return app;
    }

    public static IServiceCollection AddTipoOperacionConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TipoOperacion>(configuration.GetSection(nameof(TipoOperacion)));
        return services;
    }
}
