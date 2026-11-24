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
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;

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
    public async Task Cargar_para_revision_exige_el_rol_y_el_destino_asignado_sin_pedir_la_bodega_de_origen()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(fixture.ConnectionString);
        var aGth = await Siembra1052.EnsamblePos1052Async(fixture.ConnectionString, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var aParque = await Siembra1052.EnsamblePos1052Async(fixture.ConnectionString, Esperanza, TokenPruebas.UsuarioAId, ParqueCentral);
        using var factory = new ApiFactoryAplicar(fixture);
        using var scope = factory.Services.CreateScope();
        var revisorGth = Autorizacion(scope, TokenPruebas.RevisorSoloGthId, TokenPruebas.RolRevision);

        // El revisor no tiene la bodega de origen (Esperanza) y aun así carga el ensamble de su destino.
        var cargado = await revisorGth.CargarEnsamblePosParaRevisionAsync(aGth);
        cargado.IdEnsamblePos.ShouldBe(aGth);
        cargado.Renglones.Count.ShouldBe(3);

        await Should.ThrowAsync<NoEncontradoException>(() => revisorGth.CargarEnsamblePosParaRevisionAsync(aParque));
        await Should.ThrowAsync<NoEncontradoException>(() => revisorGth.CargarEnsamblePosParaRevisionAsync(987654));
        await Should.ThrowAsync<AccesoDenegadoException>(() =>
            Autorizacion(scope, TokenPruebas.RevisorSoloGthId).CargarEnsamblePosParaRevisionAsync(aGth));
        await Should.ThrowAsync<NoEncontradoException>(() =>
            Autorizacion(scope, TokenPruebas.RevisorSoloParqueId, TokenPruebas.RolRevision).CargarEnsamblePosParaRevisionAsync(aGth));
    }
}
