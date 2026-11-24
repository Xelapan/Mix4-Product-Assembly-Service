using Features.Tests.Infraestructura;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Common.Discovery;
using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Comun;

public class PipelineTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;

    public PipelineTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
    }

    #region Clases de prueba para Validación

    public sealed record TestValidationRequest(int Number) : IRequest<string>;

    public class TestValidationValidator : AbstractValidator<TestValidationRequest>
    {
        public TestValidationValidator()
        {
            RuleFor(x => x.Number).GreaterThan(0).WithMessage("El número debe ser mayor que 0.");
        }
    }

    public class TestValidationHandler : IRequestHandler<TestValidationRequest, string>
    {
        public static int ExecutionCount = 0;

        public Task<string> Handle(TestValidationRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref ExecutionCount);
            return Task.FromResult("OK");
        }
    }

    #endregion

    #region Clases de prueba para Transacción

    public sealed record TestTxCommand(bool ShouldFail, int BodegaId) : ICommand<int>;

    public class TestTxHandler(EnsambleCafDbContext db) : IRequestHandler<TestTxCommand, int>
    {
        public Task<int> Handle(TestTxCommand request, CancellationToken cancellationToken)
        {
            var doc = EnsamblePos.Crear(request.BodegaId, "test-user-guid", DateTime.UtcNow);
            db.EnsamblesPos.Add(doc);

            if (request.ShouldFail)
            {
                throw new InvalidOperationException("Falla forzada para probar rollback");
            }

            return Task.FromResult(doc.IdBodega);
        }
    }

    #endregion

    private IServiceProvider CrearServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Mix"] = _fixture.ConnectionString,
                ["MediatR:LicenseKey"] = "test-license-key",
                ["Mix3:IdEmpresa"] = "1",
                ["Origen:TiposEntidad:0"] = "4",
                ["Origen:TiposEntidad:1"] = "5",
                ["Destinos:TiposEntidad:0"] = "4",
                ["Destinos:TiposEntidad:1"] = "5",
                ["Destinos:TiposEntidad:2"] = "19"
            })
            .Build();

        services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(config);
        services.AddPersistencia(config);
        services.AddVerticalSlices(config);

        services.AddTransient<IRequestHandler<TestValidationRequest, string>, TestValidationHandler>();
        services.AddTransient<IValidator<TestValidationRequest>, TestValidationValidator>();
        services.AddTransient<IRequestHandler<TestTxCommand, int>, TestTxHandler>();

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Pipeline_RequestInvalido_LanzaValidationException_SinEjecutarHandler()
    {
        TestValidationHandler.ExecutionCount = 0;
        var sp = CrearServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();

        var ex = await Should.ThrowAsync<ValidationException>(async () =>
        {
            await mediator.Send(new TestValidationRequest(-5));
        });

        ex.Errors.ShouldContain(e => e.ErrorMessage == "El número debe ser mayor que 0.");
        TestValidationHandler.ExecutionCount.ShouldBe(0);
    }

    [Fact]
    public async Task Pipeline_CommandExitoso_HaceCommitDeLaTransaccion()
    {
        var sp = CrearServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();

        var result = await mediator.Send(new TestTxCommand(ShouldFail: false, BodegaId: 59));
        result.ShouldBe(59);

        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
        var count = await db.EnsamblesPos.CountAsync(d => d.IdBodega == 59 && d.IdUsuario == "test-user-guid");
        count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Pipeline_CommandConFallo_HaceRollbackDeLaTransaccion()
    {
        var sp = CrearServiceProvider();
        var mediator = sp.GetRequiredService<IMediator>();

        const int bodegaPrueba = 777;

        await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await mediator.Send(new TestTxCommand(ShouldFail: true, BodegaId: bodegaPrueba));
        });

        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
        var count = await db.EnsamblesPos.CountAsync(d => d.IdBodega == bodegaPrueba);
        count.ShouldBe(0);
    }
}
