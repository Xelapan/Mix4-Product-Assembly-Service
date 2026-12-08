using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

[Collection("Aplicar")]
public class TrasladoPanaderiaTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, PanaderiaEsperanza = 162, ParqueCentral = 269, Gth = 70373;
    private const string UuidPanPequeno = "d45037cc-dcdb-11e2-8598-002719b373e4";
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task FijarCategoriaPanAsync(string? uuid)
    {
        await using var conn = new SqlConnection(Cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = @art)
                INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, Costo, Precio, IdCategoriaPos)
                VALUES (@art, 'PAN050', 'Pan Q0.50', 0.25, 0.50, @uuid);
            ELSE
                UPDATE dbo.Gen_Articulo SET IdCategoriaPos = @uuid WHERE IdArticulo = @art;
            """, conn);
        cmd.Parameters.AddWithValue("@art", EnsamblePos1052.PanQ050);
        cmd.Parameters.AddWithValue("@uuid", (object?)uuid ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task FijarExistenciaAsync(int idBodega, int idArticulo, decimal cantidad)
    {
        await using var conn = new SqlConnection(Cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            DELETE FROM dbo.Inv_BitacoraExistenciasNegativas WHERE IdEntidad = @b AND IdArticulo = @a;
            IF EXISTS (SELECT 1 FROM dbo.Inv_Existencias WHERE IdEntidad = @b AND IdArticulo = @a)
                UPDATE dbo.Inv_Existencias SET Cantidad = @c WHERE IdEntidad = @b AND IdArticulo = @a;
            ELSE
                INSERT INTO dbo.Inv_Existencias (IdEntidad, IdArticulo, Cantidad) VALUES (@b, @a, @c);
            """, conn);
        cmd.Parameters.AddWithValue("@b", idBodega);
        cmd.Parameters.AddWithValue("@a", idArticulo);
        cmd.Parameters.AddWithValue("@c", cantidad);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<decimal?> LeerExistenciaAsync(int idBodega, int idArticulo)
    {
        await using var conn = new SqlConnection(Cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "SELECT Cantidad FROM dbo.Inv_Existencias WHERE IdEntidad = @b AND IdArticulo = @a", conn);
        cmd.Parameters.AddWithValue("@b", idBodega);
        cmd.Parameters.AddWithValue("@a", idArticulo);
        var val = await cmd.ExecuteScalarAsync();
        return val is null or DBNull ? null : (decimal)val;
    }

    [Fact]
    public async Task Panaderia_hermana_cubre_faltante_en_vista_previa_y_traslada_20_y_19_al_aplicar()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        await FijarCategoriaPanAsync(UuidPanPequeno);
        await FijarExistenciaAsync(Esperanza, EnsamblePos1052.PanQ050, 0m);
        await FijarExistenciaAsync(PanaderiaEsperanza, EnsamblePos1052.PanQ050, 0m);

        try
        {
            var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
            using var factory = new ApiFactoryAplicar(fixture);
            using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

            var vpResp = await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/vista-previa", new { });
            vpResp.StatusCode.ShouldBe(HttpStatusCode.OK, await vpResp.Content.ReadAsStringAsync());
            var vp = JsonDocument.Parse(await vpResp.Content.ReadAsStringAsync()).RootElement;
            vp.GetProperty("esAplicable").GetBoolean().ShouldBeTrue();
            vp.GetProperty("faltantes").GetArrayLength().ShouldBe(0);

            var aplicarResp = await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/aplicar", new { codigoEmpleado = AplicarHttp.CodigoValido });
            var aplicarTexto = await aplicarResp.Content.ReadAsStringAsync();
            aplicarResp.StatusCode.ShouldBe(HttpStatusCode.OK, aplicarTexto);

            var json = JsonDocument.Parse(aplicarTexto).RootElement;
            var idTe = json.GetProperty("trasladoEgreso").GetProperty("idMovInventario").GetInt32();
            var idTi = json.GetProperty("trasladoIngreso").GetProperty("idMovInventario").GetInt32();
            json.GetProperty("trasladoEgreso").GetProperty("tipo").GetInt32().ShouldBe(20);
            json.GetProperty("trasladoIngreso").GetProperty("tipo").GetInt32().ShouldBe(19);

            (await LeerExistenciaAsync(Esperanza, EnsamblePos1052.PanQ050)).ShouldBe(0m);
            (await LeerExistenciaAsync(PanaderiaEsperanza, EnsamblePos1052.PanQ050)).ShouldBe(-24.00000m);

            await using var conn = new SqlConnection(Cs);
            await conn.OpenAsync();
            await using (var cmd = new SqlCommand(
                "SELECT IdTrasladoEgreso, IdTrasladoIngreso FROM dbo.Pro_EnsambleCaf WHERE IdDocumento = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                await using var r = await cmd.ExecuteReaderAsync();
                (await r.ReadAsync()).ShouldBeTrue();
                r.GetInt32(0).ShouldBe(idTe);
                r.GetInt32(1).ShouldBe(idTi);
            }

            await using (var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Inv_BitacoraExistenciasNegativas WHERE IdMovInventario = @m AND IdEntidad = @p AND IdArticulo = @a", conn))
            {
                cmd.Parameters.AddWithValue("@m", idTe);
                cmd.Parameters.AddWithValue("@p", PanaderiaEsperanza);
                cmd.Parameters.AddWithValue("@a", EnsamblePos1052.PanQ050);
                Convert.ToInt32(await cmd.ExecuteScalarAsync()).ShouldBe(1);
            }

            await using (var cmd = new SqlCommand(
                "SELECT IdTipoMov, IdBodega, IdEntidad, Observaciones FROM dbo.Inv_Movimiento WHERE IdMovInventario IN (@te, @ti)", conn))
            {
                cmd.Parameters.AddWithValue("@te", idTe);
                cmd.Parameters.AddWithValue("@ti", idTi);
                await using var r = await cmd.ExecuteReaderAsync();
                var filas = 0;
                while (await r.ReadAsync())
                {
                    filas++;
                    r.GetString(3).ShouldContain($"Ensamble {id}");
                    if (r.GetInt32(0) == 20)
                    {
                        r.GetInt32(1).ShouldBe(PanaderiaEsperanza);
                        r.GetInt32(2).ShouldBe(Esperanza);
                    }
                    else
                    {
                        r.GetInt32(0).ShouldBe(19);
                        r.GetInt32(1).ShouldBe(Esperanza);
                        r.GetInt32(2).ShouldBe(PanaderiaEsperanza);
                    }
                }
                filas.ShouldBe(2);
            }

            var detResp = await client.GetAsync($"/api/ensambles/pos/{id}");
            detResp.StatusCode.ShouldBe(HttpStatusCode.OK);
            var det = JsonDocument.Parse(await detResp.Content.ReadAsStringAsync()).RootElement;
            det.GetProperty("idTrasladoEgreso").GetInt32().ShouldBe(idTe);
            det.GetProperty("idTrasladoIngreso").GetInt32().ShouldBe(idTi);
        }
        finally
        {
            await FijarCategoriaPanAsync(null);
        }
    }

    [Fact]
    public async Task Stock_parcial_en_cafeteria_traslada_solo_el_faltante()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        await FijarCategoriaPanAsync(UuidPanPequeno);
        await FijarExistenciaAsync(Esperanza, EnsamblePos1052.PanQ050, 1m);
        await FijarExistenciaAsync(PanaderiaEsperanza, EnsamblePos1052.PanQ050, 10m);

        try
        {
            var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
            using var factory = new ApiFactoryAplicar(fixture);
            using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

            var resp = await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/aplicar", new { codigoEmpleado = AplicarHttp.CodigoValido });
            resp.StatusCode.ShouldBe(HttpStatusCode.OK, await resp.Content.ReadAsStringAsync());

            (await LeerExistenciaAsync(Esperanza, EnsamblePos1052.PanQ050)).ShouldBe(0m);
            (await LeerExistenciaAsync(PanaderiaEsperanza, EnsamblePos1052.PanQ050)).ShouldBe(-13.00000m);
        }
        finally
        {
            await FijarCategoriaPanAsync(null);
        }
    }

    [Fact]
    public async Task Cafeteria_sin_hermana_panaderia_sigue_bloqueando_por_faltante()
    {
        await Siembra1052.ExistenciasParqueCentralAsync(Cs);
        await FijarCategoriaPanAsync(UuidPanPequeno);

        try
        {
            var id = await Siembra1052.EnsamblePos1052Async(Cs, ParqueCentral, TokenPruebas.UsuarioBId, Gth);
            using var factory = new ApiFactoryAplicar(fixture);
            using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioB());

            var resp = await client.PostAsJsonAsync($"/api/ensambles/pos/{id}/aplicar", new { codigoEmpleado = AplicarHttp.CodigoValido });
            resp.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        }
        finally
        {
            await FijarCategoriaPanAsync(null);
        }
    }
}
