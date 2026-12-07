using Features.Tests.Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Common.Exceptions;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>
/// Permisos del revisor del destino contra el contenedor: rol, destinos asignados y carga de un ensamble que no es de su
/// bodega de origen.
/// </summary>
[Collection("Aplicar")]
public class AutorizacionRevisionTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373, Direccion = 170;

    private sealed class UsuarioFalso(string idUsuarioMix3, params string[] roles) : IUsuarioActual
    {
        public string IdUsuarioMix3 => idUsuarioMix3;
        public string Nombre => "Prueba";
        public bool TieneRol(string rol) => roles.Contains(rol, StringComparer.OrdinalIgnoreCase);
    }

    private static AutorizacionCafeteria Autorizacion(IServiceScope scope, string idUsuario, params string[] roles) =>
        new(scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>(), new UsuarioFalso(idUsuario, roles),
            scope.ServiceProvider.GetRequiredService<IConfiguration>());

    [Fact]
    public async Task Los_destinos_asignados_salen_de_Gen_BusquedaBodegas_tipo_4()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var scope = factory.Services.CreateScope();

        var soloGth = await Autorizacion(scope, TokenPruebas.RevisorSoloGthId).ObtenerDestinosAsignadosAsync();
        var soloParque = await Autorizacion(scope, TokenPruebas.RevisorSoloParqueId).ObtenerDestinosAsignadosAsync();
        var todos = await Autorizacion(scope, TokenPruebas.RevisorId).ObtenerDestinosAsignadosAsync();

        soloGth.ShouldBe([Gth]);
        soloParque.ShouldBe([ParqueCentral]);
        todos.ShouldContain(Gth);
        todos.ShouldContain(ParqueCentral);
        // Gen_BusquedaBodegas (tipo 4) devuelve solo bodegas activas de los tipos que reciben ensambles.
        todos.ShouldNotContain(60);      // Cafetería Eureka, dada de baja
        todos.ShouldNotContain(99920);   // tipo 20: no es de los que reciben ensambles
    }

    [Fact]
    public void Sin_el_rol_de_revision_se_deniega_el_acceso()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var scope = factory.Services.CreateScope();

        Should.Throw<AccesoDenegadoException>(() => Autorizacion(scope, TokenPruebas.RevisorId).ValidarRolRevision());
        Should.NotThrow(() => Autorizacion(scope, TokenPruebas.RevisorId, TokenPruebas.RolRevision).ValidarRolRevision());
    }

    [Fact]
    public void El_nombre_del_rol_sale_de_la_configuracion()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var conOtroRol = factory.WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["EnsamblePos:RolRevision"] = "OTRO.Rol" })));
        using var scope = conOtroRol.Services.CreateScope();

        Should.Throw<AccesoDenegadoException>(() =>
            Autorizacion(scope, TokenPruebas.RevisorId, TokenPruebas.RolRevision).ValidarRolRevision());
        Should.NotThrow(() => Autorizacion(scope, TokenPruebas.RevisorId, "OTRO.Rol").ValidarRolRevision());
    }

    [Fact]
    public async Task Los_destinos_asignados_se_restringen_a_los_destinos_configurados()
    {
        using var factory = new ApiFactoryAplicar(fixture, entidades: new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "4",
            ["Origen:TiposEntidad:1"] = "5",
            ["Destinos:Entidades:0"] = Gth.ToString()
        });
        using var scope = factory.Services.CreateScope();

        var asignados = await Autorizacion(scope, TokenPruebas.RevisorId).ObtenerDestinosAsignadosAsync();

        asignados.ShouldBe([Gth]);
        asignados.ShouldNotContain(ParqueCentral);
    }

    [Fact]
    public async Task Incluye_destinos_tipo_9_para_usuario_asignado_y_usuario_sin_bodegas_asignadas()
    {
        using var factory = new ApiFactoryAplicar(fixture, entidades: new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "4",
            ["Origen:TiposEntidad:1"] = "5",
            ["Destinos:Entidades:0"] = Gth.ToString(),
            ["Destinos:Entidades:1"] = Direccion.ToString()
        });
        using var scope = factory.Services.CreateScope();

        var conTodas = await Autorizacion(scope, TokenPruebas.RevisorId).ObtenerDestinosAsignadosAsync();
        var sinBodegas = await Autorizacion(scope, "c8888888-8888-8888-8888-888888888888").ObtenerDestinosAsignadosAsync();
        var soloGth = await Autorizacion(scope, TokenPruebas.RevisorSoloGthId).ObtenerDestinosAsignadosAsync();
        var soloDireccionAuth = Autorizacion(scope, "f6666666-6666-6666-6666-666666666666");
        var soloDireccion = await soloDireccionAuth.ObtenerDestinosAsignadosAsync();
        var soloDireccionOrigen = await soloDireccionAuth.ObtenerBodegasPermitidasAsync();

        conTodas.ShouldBe([Direccion, Gth], ignoreOrder: true);
        sinBodegas.ShouldBe([Direccion, Gth], ignoreOrder: true);
        soloGth.ShouldBe([Gth]);
        soloDireccion.ShouldBe([Direccion]);
        soloDireccionOrigen.ShouldBeEmpty();
    }
}
