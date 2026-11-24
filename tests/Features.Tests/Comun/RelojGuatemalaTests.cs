using mix4_product_assembly_service.Common.Time;
using Shouldly;
using Xunit;

namespace Features.Tests.Comun;

public class RelojGuatemalaTests
{
    private class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public void Ahora_DevuelveHoraLocalDeGuatemala()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 10, 26, 18, 40, 0, TimeSpan.Zero));
        var reloj = new RelojGuatemala(fakeTime);

        var ahora = reloj.Ahora();

        ahora.Year.ShouldBe(2026);
        ahora.Month.ShouldBe(10);
        ahora.Day.ShouldBe(26);
        ahora.Hour.ShouldBe(12);
        ahora.Minute.ShouldBe(40);
        ahora.Second.ShouldBe(0);
    }
}
