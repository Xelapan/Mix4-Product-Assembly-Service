namespace mix4_product_assembly_service.Common.Time;

public class RelojGuatemala(TimeProvider timeProvider) : IRelojGuatemala
{
    private static readonly TimeZoneInfo ZonaGuatemala = TimeZoneInfo.FindSystemTimeZoneById("America/Guatemala");

    public DateTime Ahora()
    {
        var localOffset = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), ZonaGuatemala);
        return localOffset.DateTime;
    }
}
