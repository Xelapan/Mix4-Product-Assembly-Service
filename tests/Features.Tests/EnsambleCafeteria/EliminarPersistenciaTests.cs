using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

[Collection("Eliminar")]
public class EliminarPersistenciaTests : IAsyncLifetime
{
    private readonly BaseDatos004Fixture _fixture;
    private readonly ApiFactoryAplicar _factory;

    public EliminarPersistenciaTests(BaseDatos004Fixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactoryAplicar(fixture);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
    }

    [Fact]
    public void ModeloEF_DebajaYEstado_SonTokensDeConcurrencia()
    {
        using var db = CrearDbContext();
        var entityType = db.Model.FindEntityType(typeof(EnsamblePos))!;

        var debajaProp = entityType.FindProperty(nameof(EnsamblePos.Debaja));
        debajaProp.ShouldNotBeNull();
        debajaProp.IsConcurrencyToken.ShouldBeTrue();

        var estadoProp = entityType.FindProperty(nameof(EnsamblePos.Estado));
        estadoProp.ShouldNotBeNull();
        estadoProp.IsConcurrencyToken.ShouldBeTrue();
    }

    [Fact]
    public async Task Eliminar_PersisteDebajaYUsuario_YOcultaEnsambleSinIgnoreQueryFilters()
    {
        await using var db = CrearDbContext();

        var fechaCreacion = new DateTime(2026, 10, 28, 10, 0, 0);
        var fechaBaja = new DateTime(2026, 10, 28, 11, 0, 0);
        var doc = EnsamblePos.Crear(59, "user-persistencia-guid", fechaCreacion, 3096);

        db.EnsamblesPos.Add(doc);
        await db.SaveChangesAsync();

        doc.Eliminar(fechaBaja, 5012);
        await db.SaveChangesAsync();

        await using var dbLectura = CrearDbContext();
        var recuperado = await dbLectura.EnsamblesPos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.IdEnsamblePos == doc.IdEnsamblePos);

        recuperado.ShouldNotBeNull();
        recuperado.Debaja.ShouldBe(fechaBaja);
        recuperado.IdUsuarioBajaMix4.ShouldBe(5012);

        var count = await dbLectura.EnsamblesPos.CountAsync(d => d.IdEnsamblePos == doc.IdEnsamblePos);
        count.ShouldBe(0);
    }
}
