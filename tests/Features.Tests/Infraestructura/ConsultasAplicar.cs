using Microsoft.Data.SqlClient;

namespace Features.Tests.Infraestructura;

public sealed record MovimientoFila(
    int IdMovInventario, int IdTipoMov, int IdBodega, int IdEntidad, int Estado, decimal TotalCosto,
    decimal TotalPrecio, Guid IdUsuario, DateTime Fecha, string Observaciones, int Lineas);

public sealed record DetalleFila(int IdArticulo, decimal Cantidad, decimal Precio, decimal Costo);

public sealed record EnsamblePosFila(
    byte Estado, DateTime? FechaAplicado, int? IdEgreso, int? IdIngreso, int? IdEnsamble, int? IdRecepcion, int? IdEntrega,
    int? IdMovimientoMotivo);

/// <summary>Lecturas por SQL directo para verificar lo que escribió la aplicación del ensamble (solo pruebas).</summary>
internal static class ConsultasAplicar
{
    /// <summary>Movimientos cuya observación empieza con «Ensamble {id}» (la observación es única por ensamble).</summary>
    public static async Task<List<MovimientoFila>> MovimientosDeEnsamblePosAsync(string cs, int idEnsamblePos)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            SELECT m.IdMovInventario, m.IdTipoMov, m.IdBodega, m.IdEntidad, m.Estado, m.TotalCosto, m.TotalPrecio,
                   m.IdUsuario, m.Fecha, CAST(m.Observaciones AS nvarchar(max)),
                   (SELECT COUNT(*) FROM dbo.Inv_MovimientoDetalle d WHERE d.IdMovInventario = m.IdMovInventario)
            FROM dbo.Inv_Movimiento m
            WHERE CAST(m.Observaciones AS nvarchar(max)) LIKE @patron OR CAST(m.Observaciones AS nvarchar(max)) = @exacto
            ORDER BY m.IdMovInventario;
            """, conn);
        cmd.Parameters.AddWithValue("@patron", $"Ensamble {idEnsamblePos} %");
        cmd.Parameters.AddWithValue("@exacto", $"Ensamble {idEnsamblePos}");

        var filas = new List<MovimientoFila>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            filas.Add(new MovimientoFila(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3), r.GetInt32(4),
                r.GetDecimal(5), r.GetDecimal(6), r.GetGuid(7), r.GetDateTime(8), r.GetString(9), r.GetInt32(10)));
        return filas;
    }

    public static async Task<List<DetalleFila>> DetalleAsync(string cs, int idMovInventario)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "SELECT IdArticulo, Cantidad, Precio, Costo FROM dbo.Inv_MovimientoDetalle WHERE IdMovInventario = @id ORDER BY IdArticulo;", conn);
        cmd.Parameters.AddWithValue("@id", idMovInventario);

        var filas = new List<DetalleFila>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            filas.Add(new DetalleFila(r.GetInt32(0), r.GetDecimal(1), r.GetDecimal(2), r.GetDecimal(3)));
        return filas;
    }

    /// <summary>Existencia por artículo en la entidad; los artículos sin fila no aparecen.</summary>
    public static async Task<Dictionary<int, decimal>> ExistenciasAsync(string cs, int idEntidad, IEnumerable<int> ids)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            $"SELECT IdArticulo, Cantidad FROM dbo.Inv_Existencias WHERE IdEntidad = @e AND IdArticulo IN ({string.Join(",", ids)});", conn);
        cmd.Parameters.AddWithValue("@e", idEntidad);

        var filas = new Dictionary<int, decimal>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            filas[r.GetInt32(0)] = r.GetDecimal(1);
        return filas;
    }

    public static async Task<EnsamblePosFila> EnsamblePosAsync(string cs, int idEnsamblePos)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            SELECT Estado, FechaAplicado, IdEgreso, IdIngreso, IdEnsamble, IdRecepcion, IdEntrega, IdMovimientoMotivo
            FROM dbo.Pro_EnsambleCaf WHERE IdDocumento = @id;
            """, conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);

        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return new EnsamblePosFila(r.GetByte(0),
            r.IsDBNull(1) ? null : r.GetDateTime(1),
            r.IsDBNull(2) ? null : r.GetInt32(2), r.IsDBNull(3) ? null : r.GetInt32(3),
            r.IsDBNull(4) ? null : r.GetInt32(4), r.IsDBNull(5) ? null : r.GetInt32(5),
            r.IsDBNull(6) ? null : r.GetInt32(6), r.IsDBNull(7) ? null : r.GetInt32(7));
    }

    /// <summary>Datos de revisión del ensamble tal como quedaron en <c>Pro_EnsambleCaf</c>.</summary>
    public sealed record RevisionFila(
        byte Estado, string? IdUsuarioEnvio, int? IdUsuarioMix4Envio, DateTime? FechaEnvio, string? IdUsuarioRevision,
        int? IdUsuarioMix4Revision, DateTime? FechaRevision, string? MotivoRechazo, bool AplicadoAutomatico,
        DateTime? FechaProximoIntento);

    public static async Task<RevisionFila> RevisionAsync(string cs, int idEnsamblePos)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            SELECT Estado, IdUsuarioEnvio, IdUsuarioMix4Envio, FechaEnvio, IdUsuarioRevision, IdUsuarioMix4Revision,
                   FechaRevision, MotivoRechazo, AplicadoAutomatico, FechaProximoIntento
            FROM dbo.Pro_EnsambleCaf WHERE IdDocumento = @id;
            """, conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);

        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return new RevisionFila(r.GetByte(0),
            r.IsDBNull(1) ? null : r.GetString(1), r.IsDBNull(2) ? null : r.GetInt32(2), r.IsDBNull(3) ? null : r.GetDateTime(3),
            r.IsDBNull(4) ? null : r.GetString(4), r.IsDBNull(5) ? null : r.GetInt32(5), r.IsDBNull(6) ? null : r.GetDateTime(6),
            r.IsDBNull(7) ? null : r.GetString(7), r.GetBoolean(8), r.IsDBNull(9) ? null : r.GetDateTime(9));
    }

    /// <summary>
    /// Deja el borrador En revisión por SQL, como si la cafetería ya lo hubiera enviado: sirve para probar a quien revisa sin
    /// depender de quién creó el ensamble ni de la hora.
    /// </summary>
    public static async Task PonerEnRevisionAsync(
        string cs, int idEnsamblePos, DateTime fechaEnvio, DateTime proximoIntento, string idUsuarioEnvio = TokenPruebas.UsuarioAId)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            UPDATE dbo.Pro_EnsambleCaf
            SET Estado = 2, IdResponsable = ISNULL(IdResponsable, 98001), IdUsuarioEnvio = @u, FechaEnvio = @e, FechaProximoIntento = @p
            WHERE IdDocumento = @id;
            """, conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        cmd.Parameters.AddWithValue("@u", idUsuarioEnvio);
        cmd.Parameters.AddWithValue("@e", fechaEnvio);
        cmd.Parameters.AddWithValue("@p", proximoIntento);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task FijarFechaAsync(string cs, int idEnsamblePos, DateTime fecha)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("UPDATE dbo.Pro_EnsambleCaf SET Fecha = @f WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        cmd.Parameters.AddWithValue("@f", fecha);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task FijarEstadoAsync(string cs, int idEnsamblePos, byte estado)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("UPDATE dbo.Pro_EnsambleCaf SET Estado = @e WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        cmd.Parameters.AddWithValue("@e", estado);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Valor guardado de <c>IdResponsable</c> del ensamble.</summary>
    public static async Task AsignarResponsableAsync(string cs, int idEnsamblePos, int? idResponsable)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("UPDATE dbo.Pro_EnsambleCaf SET IdResponsable = @r WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        cmd.Parameters.AddWithValue("@r", (object?)idResponsable ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<int?> IdResponsableAsync(string cs, int idEnsamblePos)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT IdResponsable FROM dbo.Pro_EnsambleCaf WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        var valor = await cmd.ExecuteScalarAsync();
        return valor is null or DBNull ? null : (int)valor;
    }

    /// <summary>Filas de <c>Pro_Ensamble</c> (IdEnsamble, IdIngreso, IdEgreso) del ingreso indicado.</summary>
    public static async Task<List<(int IdEnsamble, int IdIngreso, int? IdEgreso)>> EnsamblesDeIngresoAsync(string cs, int idIngreso)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "SELECT IdEnsamble, IdIngreso, IdEgreso FROM dbo.Pro_Ensamble WHERE IdIngreso = @i;", conn);
        cmd.Parameters.AddWithValue("@i", idIngreso);

        var filas = new List<(int, int, int?)>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            filas.Add((r.GetInt32(0), r.GetInt32(1), r.IsDBNull(2) ? null : r.GetInt32(2)));
        return filas;
    }

    /// <summary>Σ ROUND(Cantidad × Costo, 5) y Σ ROUND(Cantidad × Precio, 5) del detalle, calculados por SQL Server.</summary>
    public static async Task<(decimal Costo, decimal Precio)> TotalesDeDetalleAsync(string cs, int idMovInventario)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            SELECT ISNULL(SUM(ROUND(Cantidad * Costo, 5)), 0), ISNULL(SUM(ROUND(Cantidad * Precio, 5)), 0)
            FROM dbo.Inv_MovimientoDetalle WHERE IdMovInventario = @id;
            """, conn);
        cmd.Parameters.AddWithValue("@id", idMovInventario);

        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetDecimal(0), r.GetDecimal(1));
    }

    /// <summary>Filas de la bitácora de existencias negativas de los movimientos indicados.</summary>
    public static async Task<List<(int IdMovInventario, int IdArticulo, int IdEntidad, decimal Cantidad, DateTime FechaOperacion)>>
        BitacoraAsync(string cs, IEnumerable<int> idsMovimiento)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand($"""
            SELECT IdMovInventario, IdArticulo, IdEntidad, Cantidad, FechaOperacion
            FROM dbo.Inv_BitacoraExistenciasNegativas
            WHERE IdMovInventario IN ({string.Join(",", idsMovimiento)}) ORDER BY Id;
            """, conn);

        var filas = new List<(int, int, int, decimal, DateTime)>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            filas.Add((r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetDecimal(3), r.GetDateTime(4)));
        return filas;
    }

    public static async Task<int> ContarEnsamblesAsync(string cs)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Pro_Ensamble;", conn);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }
}
