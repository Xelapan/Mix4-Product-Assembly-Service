using System.Globalization;
using Microsoft.Extensions.Options;

namespace mix4_product_assembly_service.Common.Configuration;

/// <summary>
/// Plazo y ritmo de la auto-aplicación de los ensambles En revisión (<c>EnsamblePos:AutoAplicacion</c>). La hora límite se
/// define con la variable de entorno <c>EnsamblePos__AutoAplicacion__HoraLimite</c> en formato de 24 horas <c>HH:mm</c>; un valor
/// que no lo cumpla impide arrancar el servicio para que un error de configuración no pase desapercibido.
/// </summary>
public sealed class OpcionesAutoAplicacion
{
    public const string Seccion = "EnsamblePos:AutoAplicacion";
    public const string FormatoEsperado = "HH:mm de 24 horas (por ejemplo 18:00 o 07:30)";

    /// <summary>Apaga el hilo de fondo; las pruebas y el mantenimiento lo usan.</summary>
    public bool Habilitada { get; set; } = true;

    /// <summary>Cada cuántos minutos se buscan los ensambles vencidos.</summary>
    public int IntervaloMinutos { get; set; } = 5;

    /// <summary>Hora del día siguiente al envío en que vence el plazo del destino.</summary>
    public string HoraLimite { get; set; } = "18:00";

    public TimeOnly HoraLimiteTiempo =>
        TryParseHora(HoraLimite, out var hora) ? hora : throw new InvalidOperationException(
            $"EnsamblePos:AutoAplicacion:HoraLimite debe tener el formato {FormatoEsperado}.");

    public static bool TryParseHora(string? valor, out TimeOnly hora) =>
        TimeOnly.TryParseExact(valor?.Trim(), ["HH:mm", "H:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out hora);
}

public static class OpcionesAutoAplicacionExtensions
{
    /// <summary>
    /// Registra y valida las opciones al arrancar: hora límite en 24 h <c>HH:mm</c>, intervalo positivo y, si la auto-aplicación
    /// está habilitada, un usuario de sistema con formato de GUID (<c>EnsamblePos:UsuarioSistema</c>).
    /// </summary>
    public static IServiceCollection AddOpcionesAutoAplicacion(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpcionesAutoAplicacion>()
            .Bind(configuration.GetSection(OpcionesAutoAplicacion.Seccion))
            .Validate(o => OpcionesAutoAplicacion.TryParseHora(o.HoraLimite, out _),
                $"{OpcionesAutoAplicacion.Seccion}:HoraLimite debe tener el formato {OpcionesAutoAplicacion.FormatoEsperado}.")
            .Validate(o => o.IntervaloMinutos is >= 1 and <= 1440,
                $"{OpcionesAutoAplicacion.Seccion}:IntervaloMinutos debe estar entre 1 y 1440.")
            .Validate(o => !o.Habilitada || Guid.TryParse(configuration["EnsamblePos:UsuarioSistema"], out _),
                "EnsamblePos:UsuarioSistema debe ser el GUID del usuario de sistema cuando la auto-aplicación está habilitada.")
            .ValidateOnStart();

        return services;
    }
}
