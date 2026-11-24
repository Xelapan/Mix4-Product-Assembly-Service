using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Shouldly;
using Xunit;

namespace Features.Tests.Persistence;

/// <summary>Columnas nuevas de <c>Pro_EnsambleCaf</c> tras migrar: opcionales y sin valor para lo ya existente.</summary>
public class MigracionResponsableTests(BaseDatosFixture fixture) : IClassFixture<BaseDatosFixture>
{
    private async Task<(string Tipo, bool EsNulo, bool TieneDefecto)?> ColumnaAsync(string columna)
    {
        await using var conn = new SqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            SELECT t.name, c.is_nullable, c.default_object_id
            FROM sys.columns c
            JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID('dbo.Pro_EnsambleCaf') AND c.name = @columna;
            """, conn);
        cmd.Parameters.AddWithValue("@columna", columna);

        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? (r.GetString(0), r.GetBoolean(1), r.GetInt32(2) != 0) : null;
    }

    [Theory]
    [InlineData("IdResponsable")]
    [InlineData("IdMovimientoMotivo")]
    public async Task La_columna_existe_como_int_nulo_y_sin_valor_por_defecto(string columna)
    {
        var info = await ColumnaAsync(columna);

        info.ShouldNotBeNull($"falta la columna {columna}");
        info.Value.Tipo.ShouldBe("int");
        info.Value.EsNulo.ShouldBeTrue();
        info.Value.TieneDefecto.ShouldBeFalse();
    }

    [Fact]
    public async Task Un_ensamble_sin_responsable_ni_movimiento_del_motivo_queda_en_NULL()
    {
        await using var conn = new SqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            INSERT INTO dbo.Pro_EnsambleCaf (IdBodega, Fecha, IdUsuario, Estado)
            VALUES (59, GETDATE(), 'a1111111-1111-1111-1111-111111111111', 0);
            SELECT IdResponsable, IdMovimientoMotivo FROM dbo.Pro_EnsambleCaf WHERE IdDocumento = SCOPE_IDENTITY();
            """, conn);

        await using var r = await cmd.ExecuteReaderAsync();
        (await r.ReadAsync()).ShouldBeTrue();
        r.IsDBNull(0).ShouldBeTrue();
        r.IsDBNull(1).ShouldBeTrue();
    }
}
