using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Seguridad;

public class AutorizacionCafeteriaTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly IConfiguration _configuration;

    public AutorizacionCafeteriaTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Mix3:IdEmpresa"] = "1",
                ["Origen:TiposEntidad:0"] = "4",
                ["Origen:TiposEntidad:1"] = "5",
                ["Destinos:TiposEntidad:0"] = "4",
                ["Destinos:TiposEntidad:1"] = "5",
                ["Destinos:TiposEntidad:2"] = "19"
            })
            .Build();
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(_fixture.ConnectionString, o =>
            {
                o.UseCompatibilityLevel(130);
                o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
            })
            .Options;
        return new EnsambleCafDbContext(options);
    }

    private class FakeUsuario(string id, string nombre = "Test") : IUsuarioActual
    {
        public string IdUsuarioMix3 => id;
        public string Nombre => nombre;
    }

    [Fact]
    public async Task ValidarBodegaAsync_UsuarioA_Bodega59Permitida_NoLanza()
    {
        await using var db = CrearDbContext();
        var usuario = new FakeUsuario(TokenPruebas.UsuarioAId);
        var auth = new AutorizacionCafeteria(db, usuario, _configuration);

        await Should.NotThrowAsync(async () => await auth.ValidarBodegaAsync(59));
    }

    [Fact]
    public async Task ValidarBodegaAsync_UsuarioA_Bodega269Ajena_LanzaAccesoDenegadoException()
    {
        await using var db = CrearDbContext();
        var usuario = new FakeUsuario(TokenPruebas.UsuarioAId);
        var auth = new AutorizacionCafeteria(db, usuario, _configuration);

        await Should.ThrowAsync<AccesoDenegadoException>(async () => await auth.ValidarBodegaAsync(269));
    }

    [Fact]
    public async Task CargarEnsamblePosAsync_EnsambleInexistente_LanzaNoEncontradoException()
    {
        await using var db = CrearDbContext();
        var usuario = new FakeUsuario(TokenPruebas.UsuarioAId);
        var auth = new AutorizacionCafeteria(db, usuario, _configuration);

        await Should.ThrowAsync<NoEncontradoException>(async () => await auth.CargarEnsamblePosAsync(99999));
    }

    [Fact]
    public async Task CargarEnsamblePosAsync_EnsambleDeBodegaAjena_LanzaNoEncontradoException()
    {
        await using var db = CrearDbContext();
        var doc = EnsamblePos.Crear(269, TokenPruebas.UsuarioBId, DateTime.UtcNow);
        db.EnsamblesPos.Add(doc);
        await db.SaveChangesAsync();

        var usuarioA = new FakeUsuario(TokenPruebas.UsuarioAId);
        var auth = new AutorizacionCafeteria(db, usuarioA, _configuration);

        await Should.ThrowAsync<NoEncontradoException>(async () => await auth.CargarEnsamblePosAsync(doc.IdEnsamblePos));
    }

    private async Task<int> CrearEnsamblePosAsync(int idBodega, string idUsuario)
    {
        await using var db = CrearDbContext();
        var doc = EnsamblePos.Crear(idBodega, idUsuario, DateTime.UtcNow);
        db.EnsamblesPos.Add(doc);
        await db.SaveChangesAsync();
        return doc.IdEnsamblePos;
    }

    [Fact]
    public async Task ValidarEnsamblePosAsync_UsuarioA_EnsambleDeBodega59_DevuelveBodegaYBorrador()
    {
        var idEnsamblePos = await CrearEnsamblePosAsync(59, TokenPruebas.UsuarioAId);
        await using var db = CrearDbContext();
        var auth = new AutorizacionCafeteria(db, new FakeUsuario(TokenPruebas.UsuarioAId), _configuration);

        var (idBodega, estado) = await auth.ValidarEnsamblePosAsync(idEnsamblePos);

        idBodega.ShouldBe(59);
        estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public async Task ValidarEnsamblePosAsync_EnsamblePosAplicado_DevuelveEstadoAplicado()
    {
        var idEnsamblePos = await CrearEnsamblePosAsync(59, TokenPruebas.UsuarioAId);
        await using var db = CrearDbContext();
        await db.Database.ExecuteSqlAsync($"UPDATE dbo.Pro_EnsambleCaf SET Estado = 1 WHERE IdDocumento = {idEnsamblePos}");
        var auth = new AutorizacionCafeteria(db, new FakeUsuario(TokenPruebas.UsuarioAId), _configuration);

        var (_, estado) = await auth.ValidarEnsamblePosAsync(idEnsamblePos);

        estado.ShouldBe(EstadoEnsamblePos.Aplicado);
    }

    [Fact]
    public async Task ValidarEnsamblePosAsync_EnsambleDeBodega269_LanzaNoEncontradoException()
    {
        var idEnsamblePos = await CrearEnsamblePosAsync(269, TokenPruebas.UsuarioBId);
        await using var db = CrearDbContext();
        var auth = new AutorizacionCafeteria(db, new FakeUsuario(TokenPruebas.UsuarioAId), _configuration);

        await Should.ThrowAsync<NoEncontradoException>(async () => await auth.ValidarEnsamblePosAsync(idEnsamblePos));
    }

    [Fact]
    public async Task ValidarEnsamblePosAsync_EnsambleInexistente_LanzaNoEncontradoException()
    {
        await using var db = CrearDbContext();
        var auth = new AutorizacionCafeteria(db, new FakeUsuario(TokenPruebas.UsuarioAId), _configuration);

        await Should.ThrowAsync<NoEncontradoException>(async () => await auth.ValidarEnsamblePosAsync(99999));
    }

    [Fact]
    public async Task ValidarEnsamblePosAsync_NoInstanciaElAgregado()
    {
        var idEnsamblePos = await CrearEnsamblePosAsync(59, TokenPruebas.UsuarioAId);
        await using var db = CrearDbContext();
        var auth = new AutorizacionCafeteria(db, new FakeUsuario(TokenPruebas.UsuarioAId), _configuration);

        await auth.ValidarEnsamblePosAsync(idEnsamblePos);

        db.ChangeTracker.Entries<EnsamblePos>().ShouldBeEmpty();
        db.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerBodegasPermitidasAsync_UsuarioSinBodegasAsignadas_DevuelveSoloCafeteriasDeEmpresa1()
    {
        await using var db = CrearDbContext();
        var usuario = new FakeUsuario(TokenPruebas.UsuarioSinBodegasId);
        var auth = new AutorizacionCafeteria(db, usuario, _configuration);

        var permitidas = await auth.ObtenerBodegasPermitidasAsync();

        // Cafeterías activas de empresa 1: 59 y 269 (60 dada de baja excluida, 70373 tipo 19 excluida)
        permitidas.ShouldContain(59);
        permitidas.ShouldContain(269);
        permitidas.ShouldNotContain(60);
        permitidas.ShouldNotContain(70373);
    }
}
