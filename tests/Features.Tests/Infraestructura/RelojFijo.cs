namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="TimeProvider"/> con un instante fijo: permite fechar el ensamble 1052 el 26/10/2026 12:40 de Guatemala
/// (18:40 UTC) sin depender del reloj del equipo.
/// </summary>
internal sealed class RelojFijo(DateTimeOffset instanteUtc) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => instanteUtc;
}
