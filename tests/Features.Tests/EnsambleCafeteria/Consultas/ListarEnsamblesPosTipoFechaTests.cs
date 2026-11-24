using System.Net;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// <c>tipoFecha</c> elige si el rango filtra y ordena por <c>Fecha</c> o por <c>FechaAplicado</c>. La siembra usa agosto
/// de 2026 con fechas de creación y de aplicación distintas: X (crea 10, aplica 12), Y (crea 14, aplica 11) y el
/// borrador Z (crea 11).
/// </summary>
[Collection("Consultas")]
public class ListarEnsamblesPosTipoFechaTests(ConsultasFixture fixture)
{
    private static readonly SemaphoreSlim Candado = new(1, 1);
    private static (int X, int Y, int Z)? _ids;

    private async Task<(int X, int Y, int Z)> SembrarAsync()
    {
        await Candado.WaitAsync();
        try
        {
            if (_ids is { } ya)
                return ya;

            async Task<int> Insertar(SqlConnection conn, DateTime fecha, DateTime? aplicado)
            {
                await using var cmd = new SqlCommand("""
                    INSERT INTO dbo.Pro_EnsambleCaf (IdBodega, IdDestino, Fecha, IdUsuario, Estado, IdMotivo, Observaciones, FechaAplicado)
                    OUTPUT INSERTED.IdDocumento
                    VALUES (59, NULL, @f, 'a1111111-1111-1111-1111-111111111111', @e, 43, NULL, @a);
                    """, conn);
                cmd.Parameters.AddWithValue("@f", fecha);
                cmd.Parameters.AddWithValue("@e", (byte)(aplicado is null ? 0 : 1));
                cmd.Parameters.AddWithValue("@a", (object?)aplicado ?? DBNull.Value);
                return (int)(await cmd.ExecuteScalarAsync())!;
            }

            await using var conexion = new SqlConnection(fixture.ConnectionString);
            await conexion.OpenAsync();
            var x = await Insertar(conexion, new(2026, 8, 10, 10, 0, 0), new(2026, 8, 12, 10, 0, 0));
            var y = await Insertar(conexion, new(2026, 8, 14, 10, 0, 0), new(2026, 8, 11, 10, 0, 0));
            var z = await Insertar(conexion, new(2026, 8, 11, 8, 0, 0), null);
            _ids = (x, y, z);
            return _ids.Value;
        }
        finally
        {
            Candado.Release();
        }
    }

    private async Task<JsonElement> ListarAsync(string consulta)
    {
        await SembrarAsync();
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var respuesta = await client.GetAsync($"/api/ensambles/pos?{consulta}");
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        return await respuesta.JsonAsync();
    }

    private static int[] Ids(JsonElement pagina) =>
        [.. pagina.GetProperty("elementos").EnumerateArray().Select(e => e.GetProperty("idEnsamblePos").GetInt32())];

    [Theory]
    [InlineData("")]
    [InlineData("&tipoFecha=creacion")]
    [InlineData("&tipoFecha=CREACION")]
    public async Task Creacion_es_el_defecto_y_filtra_por_Fecha(string tipo)
    {
        var (x, _, z) = await SembrarAsync();

        var pagina = await ListarAsync($"fechaInicio=2026-08-10&fechaFin=2026-08-11{tipo}");

        Ids(pagina).ShouldBe([z, x]);
        pagina.GetProperty("total").GetInt32().ShouldBe(2);
    }

    [Theory]
    [InlineData("aplicacion")]
    [InlineData("Aplicacion")]
    public async Task Aplicacion_filtra_por_FechaAplicado_y_excluye_borradores(string tipo)
    {
        var (_, y, _) = await SembrarAsync();

        var pagina = await ListarAsync($"fechaInicio=2026-08-10&fechaFin=2026-08-11&tipoFecha={tipo}");

        Ids(pagina).ShouldBe([y]);
        pagina.GetProperty("total").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Aplicacion_ordena_por_FechaAplicado_descendente()
    {
        var (x, y, _) = await SembrarAsync();

        var pagina = await ListarAsync("fechaInicio=2026-08-11&fechaFin=2026-08-12&tipoFecha=aplicacion");

        Ids(pagina).ShouldBe([x, y]);
    }

    [Fact]
    public async Task Creacion_ordena_por_Fecha_descendente()
    {
        var (x, y, _) = await SembrarAsync();

        var pagina = await ListarAsync("fechaInicio=2026-08-10&fechaFin=2026-08-14&estado=Aplicado");

        Ids(pagina).ShouldBe([y, x]);
    }

    [Fact]
    public async Task Resumen_respeta_tipoFecha()
    {
        var creacion = await ListarAsync("fechaInicio=2026-08-10&fechaFin=2026-08-11");
        var aplicacion = await ListarAsync("fechaInicio=2026-08-10&fechaFin=2026-08-11&tipoFecha=aplicacion");

        creacion.GetProperty("resumen").GetProperty("totalBorradores").GetInt32().ShouldBe(1);
        creacion.GetProperty("resumen").GetProperty("totalAplicados").GetInt32().ShouldBe(1);
        aplicacion.GetProperty("resumen").GetProperty("totalBorradores").GetInt32().ShouldBe(0);
        aplicacion.GetProperty("resumen").GetProperty("totalAplicados").GetInt32().ShouldBe(1);
    }

    [Theory]
    [InlineData("tipoFecha=otra")]
    [InlineData("tipoFecha=1")]
    public async Task Un_tipoFecha_invalido_responde_400(string filtro)
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos?fechaInicio=2026-08-10&fechaFin=2026-08-11&{filtro}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }
}
