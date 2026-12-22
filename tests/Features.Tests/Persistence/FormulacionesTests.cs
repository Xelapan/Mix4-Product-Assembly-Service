using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Persistence;

/// <summary>
/// Adaptador real de fórmulas contra un contenedor con un <c>Pro_ObtenerFormulacion</c> de pruebas que devuelve los insumos
/// del 1053: mismas fórmulas que antes y menos comandos SQL (un conteo y una lectura de precios por cálculo, y el SP una
/// vez por cada (artículo, cantidad) con exactamente una fórmula).
/// </summary>
public class FormulacionesTests(BaseDatosFormulacionesFixture fixture) : IClassFixture<BaseDatosFormulacionesFixture>
{
    private static IReadOnlyList<ItemSolicitado> Items1053 { get; } = Datos1053.CantidadReferencia
        .Select(c => new ItemSolicitado(c.Key, new Cantidad(c.Value)))
        .ToList();

    private (EnsambleCafDbContext Db, SqlCapturado Sql) CrearContexto()
    {
        var sql = new SqlCapturado();
        var opciones = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(fixture.ConnectionString, o => o.UseCompatibilityLevel(130))
            .AddInterceptors(sql)
            .Options;
        return (new EnsambleCafDbContext(opciones), sql);
    }

    private static bool EsConteo(string c) => c.Contains("[Pro_Formulacion]");
    private static bool EsProcedimiento(string c) => c.Contains("Pro_ObtenerFormulacion");
    private static bool EsLecturaDePrecios(string c) => c.Contains("[Precio]") && !EsConteo(c);

    [Fact]
    public async Task ObtenerVarias_devuelve_una_formulacion_por_item_en_el_mismo_orden_con_las_cifras_del_1053()
    {
        var (db, _) = CrearContexto();
        await using var contexto = db;

        var resultado = await new Formulaciones(db).ObtenerVariasAsync(Items1053, CancellationToken.None);

        resultado.Count.ShouldBe(Items1053.Count);
        for (var i = 0; i < Items1053.Count; i++)
        {
            var esperada = Datos1053.Formulaciones[Items1053[i].IdArticulo];
            resultado[i].FormulasAutorizadas.ShouldBe(esperada.FormulasAutorizadas, $"artículo {Items1053[i].IdArticulo}");
            resultado[i].Insumos.ShouldBe(esperada.Insumos, $"artículo {Items1053[i].IdArticulo}");
        }
    }

    [Fact]
    public async Task ObtenerVarias_del_1053_usa_un_conteo_una_lectura_de_precios_y_un_SP_por_articulo_con_formula()
    {
        var (db, sql) = CrearContexto();
        await using var contexto = db;

        await new Formulaciones(db).ObtenerVariasAsync(Items1053, CancellationToken.None);

        // 15 artículos, 13 con fórmula (Huevos revueltos y Pan sin mantequilla no tienen).
        sql.Comandos.Count(EsConteo).ShouldBe(1, string.Join("\n", sql.Comandos));
        sql.Comandos.Count(EsProcedimiento).ShouldBe(13, string.Join("\n", sql.Comandos));
        sql.Comandos.Count(EsLecturaDePrecios).ShouldBe(1, string.Join("\n", sql.Comandos));
        sql.Comandos.Count.ShouldBe(15);
    }

    [Fact]
    public async Task ObtenerVarias_con_el_mismo_articulo_en_dos_cantidades_ejecuta_el_SP_por_cada_cantidad_y_cuenta_una_vez()
    {
        var (db, sql) = CrearContexto();
        await using var contexto = db;

        var resultado = await new Formulaciones(db).ObtenerVariasAsync(
            [new ItemSolicitado(Datos1053.Arroz, new Cantidad(2m)), new ItemSolicitado(Datos1053.Arroz, new Cantidad(4m))],
            CancellationToken.None);

        resultado[0].Insumos.Single().Cantidad.Valor.ShouldBe(0.18420m);
        resultado[1].Insumos.Single().Cantidad.Valor.ShouldBe(0.36840m);
        sql.Comandos.Count(EsConteo).ShouldBe(1);
        sql.Comandos.Count(EsProcedimiento).ShouldBe(2);
        sql.Comandos.Count(EsLecturaDePrecios).ShouldBe(1);
    }

    [Fact]
    public async Task ObtenerVarias_con_dos_formulas_autorizadas_devuelve_el_conteo_sin_insumos_ni_SP()
    {
        var (db, sql) = CrearContexto();
        await using var contexto = db;

        var resultado = await new Formulaciones(db).ObtenerVariasAsync(
            [new ItemSolicitado(BaseDatosFormulacionesFixture.ArticuloConDosFormulas, new Cantidad(1m))], CancellationToken.None);

        resultado.Single().FormulasAutorizadas.ShouldBe(2);
        resultado.Single().Insumos.ShouldBeEmpty();
        sql.Comandos.ShouldHaveSingleItem().ShouldContain("[Pro_Formulacion]");
    }

    [Fact]
    public async Task ObtenerVarias_de_articulo_sin_formula_o_dado_de_baja_devuelve_cero_formulas()
    {
        var (db, sql) = CrearContexto();
        await using var contexto = db;

        var resultado = await new Formulaciones(db).ObtenerVariasAsync(
            [new ItemSolicitado(BaseDatosFormulacionesFixture.ArticuloSinFormula, new Cantidad(1m)),
             new ItemSolicitado(BaseDatosFormulacionesFixture.ArticuloDeBaja, new Cantidad(1m))],
            CancellationToken.None);

        resultado.ShouldAllBe(f => f.FormulasAutorizadas == 0 && f.Insumos.Count == 0);
        sql.Comandos.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ObtenerVarias_sin_items_no_consulta_nada()
    {
        var (db, sql) = CrearContexto();
        await using var contexto = db;

        var resultado = await new Formulaciones(db).ObtenerVariasAsync([], CancellationToken.None);

        resultado.ShouldBeEmpty();
        sql.Comandos.ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerAsync_sigue_devolviendo_la_misma_formulacion_que_ObtenerVarias()
    {
        var (db, _) = CrearContexto();
        await using var contexto = db;
        var adaptador = new Formulaciones(db);

        var una = await adaptador.ObtenerAsync(Datos1053.Tipico, new Cantidad(3m), CancellationToken.None);
        var varias = await adaptador.ObtenerVariasAsync(
            [new ItemSolicitado(Datos1053.Tipico, new Cantidad(3m))], CancellationToken.None);

        una.FormulasAutorizadas.ShouldBe(varias.Single().FormulasAutorizadas);
        una.Insumos.ShouldBe(varias.Single().Insumos);
        una.Insumos.ShouldBe(Datos1053.Formulaciones[Datos1053.Tipico].Insumos);
    }

    [Fact]
    public async Task ObtenerVarias_excluye_insumos_dados_de_baja_en_Gen_Articulo()
    {
        var (db, _) = CrearContexto();
        await using var contexto = db;

        var resultado = await new Formulaciones(db).ObtenerVariasAsync(
            [new ItemSolicitado(BaseDatosFormulacionesFixture.ArticuloConInsumoDeBaja, new Cantidad(1m))],
            CancellationToken.None);

        var formulacion = resultado.Single();
        formulacion.FormulasAutorizadas.ShouldBe(1);
        formulacion.Insumos.ShouldHaveSingleItem();
        formulacion.Insumos[0].IdArticulo.ShouldBe(BaseDatosFormulacionesFixture.InsumoActivoDePrueba);
        formulacion.Insumos[0].Precio.Valor.ShouldBe(2.50000m);
    }
}
