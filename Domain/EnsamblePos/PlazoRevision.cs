namespace mix4_product_assembly_service.Domain.EnsamblePos;

/// <summary>Plazo para que el destino resuelva un ensamble en revisión.</summary>
public static class PlazoRevision
{
    /// <summary>
    /// Hora límite del día siguiente a <paramref name="desde"/>. Un ensamble enviado el lunes a cualquier hora vence el martes
    /// a la hora límite, y un intento fallido se repite a la misma hora del día siguiente.
    /// </summary>
    public static DateTime Vencimiento(DateTime desde, TimeOnly horaLimite) =>
        desde.Date.AddDays(1).Add(horaLimite.ToTimeSpan());
}
