using Microsoft.Data.SqlClient;

namespace Features.Tests.Infraestructura;

/// <summary>
/// Comprobación de «no se escribió nada» por suma de verificación de las tablas de inventario que toca aplicar. No incluye
/// <c>Pro_EnsambleCaf</c>: enviar a revisión cambia su estado aunque validar después falle, y eso se prueba aparte.
/// </summary>
internal static class Verificacion
{
    private static readonly string[] Tablas =
    [
        "Inv_Movimiento", "Inv_MovimientoDetalle", "Inv_Existencias", "Inv_BitacoraExistenciasNegativas",
        "Pro_Ensamble",
    ];

    /// <summary>
    /// Por cada tabla, <c>COUNT(*)</c> y <c>CHECKSUM_AGG(BINARY_CHECKSUM(*))</c>, en una sola cadena comparable. Dos
    /// llamadas devuelven lo mismo si y solo si ninguna fila cambió (las columnas <c>text</c> no entran en el checksum,
    /// pero sí el conteo y el resto de columnas).
    /// </summary>
    public static async Task<string> SumaVerificacionAsync(string connectionString)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();

        var partes = new List<string>();
        foreach (var tabla in Tablas)
        {
            await using var cmd = new SqlCommand(
                $"SELECT COUNT(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM dbo.{tabla};", conn);
            await using var lector = await cmd.ExecuteReaderAsync();
            await lector.ReadAsync();
            partes.Add($"{tabla}:{lector.GetInt32(0)}:{lector.GetInt32(1)}");
        }

        return string.Join("|", partes);
    }
}
