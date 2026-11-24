using Microsoft.Data.SqlClient;

namespace Features.Tests.Infraestructura;

/// <summary>Fila de <c>Pro_EnsambleCaf</c> tal como está en la base (sin pasar por el agregado).</summary>
public sealed record EnsamblePosSqlFila(
    int IdEnsamblePos, int IdBodega, int? IdDestino, DateTime Fecha, string IdUsuario, byte Estado, int? IdMotivo,
    string? Observaciones, int? IdEgreso, int? IdIngreso, int? IdRecepcion, int? IdEntrega, int Renglones);

/// <summary>Línea de <c>Inv_MovimientoDetalle</c> con el nombre del artículo.</summary>
public sealed record LineaMovimientoSql(int IdArticulo, string Articulo, decimal Cantidad, decimal Costo);

/// <summary>
/// Lecturas de verificación por SQL directo para las pruebas de consulta: el valor esperado se obtiene
/// de la base, no de la API que se prueba. Para «cero escrituras» reutiliza
/// <see cref="Verificacion.SumaVerificacionAsync"/>. Solo pruebas.
/// </summary>
internal static class ConsultasSql
{
    /// <summary>Ensambles (de una bodega o de todas) con su conteo de renglones, del más reciente al más antiguo.</summary>
    public static async Task<List<EnsamblePosSqlFila>> EnsamblesPosAsync(string cs, int? idBodega = null)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            SELECT d.IdDocumento, d.IdBodega, d.IdDestino, d.Fecha, d.IdUsuario, d.Estado, d.IdMotivo, d.Observaciones,
                   d.IdEgreso, d.IdIngreso, d.IdRecepcion, d.IdEntrega,
                   (SELECT COUNT(*) FROM dbo.Pro_EnsambleCafDetalle r WHERE r.IdDocumento = d.IdDocumento)
            FROM dbo.Pro_EnsambleCaf d
            WHERE @bodega IS NULL OR d.IdBodega = @bodega
            ORDER BY d.Fecha DESC, d.IdDocumento DESC;
            """, conn);
        cmd.Parameters.AddWithValue("@bodega", (object?)idBodega ?? DBNull.Value);

        var filas = new List<EnsamblePosSqlFila>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            filas.Add(new EnsamblePosSqlFila(
                r.GetInt32(0), r.GetInt32(1), Nulo<int>(r, 2), r.GetDateTime(3), r.GetString(4), r.GetByte(5),
                Nulo<int>(r, 6), r.IsDBNull(7) ? null : r.GetString(7), Nulo<int>(r, 8), Nulo<int>(r, 9),
                Nulo<int>(r, 10), Nulo<int>(r, 11), r.GetInt32(12)));
        return filas;
    }

    public static async Task<EnsamblePosSqlFila> EnsamblePosAsync(string cs, int idEnsamblePos) =>
        (await EnsamblesPosAsync(cs)).Single(d => d.IdEnsamblePos == idEnsamblePos);

    /// <summary><c>TotalCosto</c> de un movimiento (el del ingreso es el «costo» del listado).</summary>
    public static async Task<decimal> TotalCostoAsync(string cs, int idMovInventario)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "SELECT TotalCosto FROM dbo.Inv_Movimiento WHERE IdMovInventario = @id;", conn);
        cmd.Parameters.AddWithValue("@id", idMovInventario);
        return (decimal)(await cmd.ExecuteScalarAsync())!;
    }

    /// <summary>Líneas del egreso (materias primas descargadas) con el nombre del artículo, por nombre.</summary>
    public static async Task<List<LineaMovimientoSql>> LineasDeMovimientoAsync(string cs, int idMovInventario)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            SELECT m.IdArticulo, a.Nombre, m.Cantidad, m.Costo
            FROM dbo.Inv_MovimientoDetalle m
            INNER JOIN dbo.Gen_Articulo a ON a.IdArticulo = m.IdArticulo
            WHERE m.IdMovInventario = @id
            ORDER BY a.Nombre, m.IdArticulo;
            """, conn);
        cmd.Parameters.AddWithValue("@id", idMovInventario);

        var filas = new List<LineaMovimientoSql>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            filas.Add(new LineaMovimientoSql(r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetDecimal(3)));
        return filas;
    }

    /// <summary>Nombre de usuario de Mix3 en <c>aspnet_Users</c>, o <c>null</c> si no hay fila.</summary>
    public static async Task<string?> NombreUsuarioAsync(string cs, Guid userId)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT UserName FROM dbo.aspnet_Users WHERE UserId = @id;", conn);
        cmd.Parameters.AddWithValue("@id", userId);
        return (string?)await cmd.ExecuteScalarAsync();
    }

    /// <summary>
    /// Ejecuta <paramref name="accion"/> y devuelve <c>true</c> si la suma de verificación de las tablas de
    /// <see cref="Verificacion"/> es la misma antes y después.
    /// </summary>
    public static async Task<bool> SinEscriturasAsync(string cs, Func<Task> accion)
    {
        var antes = await Verificacion.SumaVerificacionAsync(cs);
        await accion();
        var despues = await Verificacion.SumaVerificacionAsync(cs);
        return antes == despues;
    }

    private static T? Nulo<T>(SqlDataReader r, int i) where T : struct => r.IsDBNull(i) ? null : r.GetFieldValue<T>(i);
}
