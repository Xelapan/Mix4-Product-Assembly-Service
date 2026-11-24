using Domain.Tests.Datos;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace Features.Tests.Infraestructura;

/// <summary>Entidades de prueba que crea <see cref="Siembra1052.EntidadesAsync"/>.</summary>
public sealed record EntidadesPrueba(int DestinoDeBaja, int DestinoTienda, int DestinoTipoNoPermitido);

/// <summary>
/// Siembra por SQL de las existencias «Antes» del ensamble 1052 y creación del ensamble con el dominio.
/// Cada prueba vuelve a sembrar antes de aplicar, de modo que quedan aisladas aunque compartan
/// contenedor. Solo para pruebas: usa <see cref="SqlConnection"/>.
/// </summary>
internal static class Siembra1052
{
    public const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;

    /// <summary>Ids elegidos para no chocar con <c>Esquema/mix3-minimo.sql</c> (59, 60, 269, 70373, 99920).</summary>
    public const int IdDestinoDeBaja = 99931, IdDestinoTienda = 99932, IdDestinoTipoNoPermitido = 99933;

    private static readonly DateTime FechaEnsamblePos = new(2026, 10, 27, 12, 0, 0);

    /// <summary>Los 10 ítems del 1052 (platos y opciones).</summary>
    private static IReadOnlyList<int> IdsItems => [.. EnsamblePos1052.Catalogo.Keys];

    /// <summary>Las 14 materias primas del 1052.</summary>
    private static IReadOnlyList<int> IdsMateriasPrimas => [.. EnsamblePos1052.ExistenciasEsperanza.Keys];

    /// <summary>
    /// Crea (si no existen) un destino dado de baja, un destino tienda (IdTipoEntidad 4) y un destino de tipo no
    /// permitido (20), para los casos de validación del destino.
    /// </summary>
    public static async Task<EntidadesPrueba> EntidadesAsync(string connectionString)
    {
        const string sql = """
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = @baja)
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES (@baja, 'DBAJA', 'Destino de baja', 19, 1, NULL, '2023-11-07 10:43:45');
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = @tienda)
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES (@tienda, 'TIENDA', 'Tienda de prueba', 4, 1, NULL, NULL);
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = @tipo20)
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES (@tipo20, 'TIPO20', 'Destino de tipo no permitido', 20, 1, NULL, NULL);
            -- El revisor general tiene asignadas estas entidades, como las sembradas en mix3-minimo.sql.
            INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo)
            SELECT 'd4444444-4444-4444-4444-444444444444', e.IdEntidad, 2
            FROM dbo.Gen_Entidad e
            WHERE e.IdEntidad IN (@baja, @tienda, @tipo20)
              AND NOT EXISTS (SELECT 1 FROM dbo.Sis_UsuarioEntidades u
                              WHERE u.IdUsuario = 'd4444444-4444-4444-4444-444444444444' AND u.IdEntidad = e.IdEntidad AND u.IdTipo = 2);
            """;

        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@baja", IdDestinoDeBaja);
        cmd.Parameters.AddWithValue("@tienda", IdDestinoTienda);
        cmd.Parameters.AddWithValue("@tipo20", IdDestinoTipoNoPermitido);
        await cmd.ExecuteNonQueryAsync();

        return new EntidadesPrueba(IdDestinoDeBaja, IdDestinoTienda, IdDestinoTipoNoPermitido);
    }

    /// <summary>
    /// Existencias «Antes» de Cafeteria Esperanza: las 14 materias primas, con Pan Q0.50
    /// <paramref name="panQ050"/>, y los 10 ítems en 0.00000. DELETE + INSERT de esos 24 artículos en la cafetería y
    /// borra sus filas en los destinos (<paramref name="destinosALimpiar"/>; por defecto GTH y la tienda de prueba).
    /// </summary>
    public static Task ExistenciasEsperanzaAsync(
        string connectionString, decimal panQ050 = 50.00000m, IEnumerable<int>? destinosALimpiar = null)
    {
        var materias = EnsamblePos1052.ExistenciasEsperanza
            .ToDictionary(e => e.Key, e => e.Key == EnsamblePos1052.PanQ050 ? new Cantidad(panQ050) : e.Value);
        return SembrarAsync(connectionString, Esperanza, materias, destinosALimpiar);
    }

    /// <summary>
    /// Existencias de Cafeteria Parque Central (<see cref="Domain.Tests.Datos.ParqueCentral.Existencias"/>: Pan Q0.50 en
    /// 0.00000, las otras 13 en 1000) y los 10 ítems en 0.00000.
    /// </summary>
    public static Task ExistenciasParqueCentralAsync(string connectionString, IEnumerable<int>? destinosALimpiar = null) =>
        SembrarAsync(connectionString, ParqueCentral, Domain.Tests.Datos.ParqueCentral.Existencias, destinosALimpiar);

    /// <summary>Fija la existencia de un artículo en una bodega (DELETE + INSERT), p. ej. un saldo negativo.</summary>
    public static async Task FijarExistenciaAsync(string connectionString, int idBodega, int idArticulo, decimal cantidad)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            DELETE FROM dbo.Inv_Existencias WHERE IdEntidad = @e AND IdArticulo = @a;
            INSERT INTO dbo.Inv_Existencias (IdEntidad, IdArticulo, Cantidad) VALUES (@e, @a, @c);
            """, conn);
        cmd.Parameters.AddWithValue("@e", idBodega);
        cmd.Parameters.AddWithValue("@a", idArticulo);
        cmd.Parameters.Add(new SqlParameter("@c", System.Data.SqlDbType.Decimal) { Precision = 18, Scale = 5, Value = cantidad });
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Fuerza <c>IdDestino</c> del ensamble por SQL (casos que el agregado no permite, como destino = cafetería).</summary>
    public static async Task FijarDestinoAsync(string connectionString, int idEnsamblePos, int idDestino)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "UPDATE dbo.Pro_EnsambleCaf SET IdDestino = @d WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@d", idDestino);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Quita el motivo del ensamble por SQL (el agregado ya no permite aplicarlo sin motivo, pero sí guardarlo así).</summary>
    public static async Task QuitarMotivoAsync(string connectionString, int idEnsamblePos)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "UPDATE dbo.Pro_EnsambleCaf SET IdMotivo = NULL WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Cambia el motivo del ensamble por SQL, sin pasar por la validación del encabezado.</summary>
    public static async Task FijarMotivoAsync(string connectionString, int idEnsamblePos, int idMotivo)
    {
        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "UPDATE dbo.Pro_EnsambleCaf SET IdMotivo = @m WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@m", idMotivo);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// ensamble 1052 en borrador: Renglón 1 Pollo ×4 (Porción ensalada, Limonada, Pan con ajo), Renglón 2 Pollo ×2 (Porción ensalada,
    /// Jugo Papaya, Pan sin mantequilla), Renglón 3 Chuleta ×2 (Arroz, Ensalada mixta, Limonada, Pan con ajo, Pan con
    /// mantequilla), motivo 43 y observación «Almuerzo personal turno mañana». Con <paramref name="conRenglones"/> en
    /// false queda sin renglones. Devuelve el <c>IdEnsamble</c>.
    /// </summary>
    public static async Task<int> EnsamblePos1052Async(
        string connectionString, int idBodega, string idUsuario, int? idDestino, bool conRenglones = true)
    {
        var ensamblePos = Encabezado(idBodega, idUsuario, idDestino);
        return await GuardarAsync(connectionString, ensamblePos, conRenglones ? AgregarRenglones1052 : null);
    }

    /// <summary>Id del primer platillo sintético sin fórmula de <see cref="EnsamblePos20RenglonesAsync"/>.</summary>
    public const int PrimerPlatilloSintetico = 90001;

    /// <summary>
    /// Los 3 renglones del 1052 más <paramref name="extras"/> renglones de platillos sintéticos sin fórmula
    /// (ids desde <see cref="PrimerPlatilloSintetico"/>, ×1, sin opciones). Con 17 extras son 20 renglones. Quien aplique
    /// debe dar de alta esos platillos en el catálogo del doble (<see cref="CatalogoPlatillosSinteticos"/>).
    /// </summary>
    public static async Task<int> EnsamblePos20RenglonesAsync(
        string connectionString, int idBodega, string idUsuario, int? idDestino, int extras = 17)
    {
        var ensamblePos = Encabezado(idBodega, idUsuario, idDestino);
        return await GuardarAsync(connectionString, ensamblePos, d =>
        {
            AgregarRenglones1052(d);
            for (var i = 0; i < extras; i++)
                d.AgregarRenglon(PrimerPlatilloSintetico + i, new Cantidad(1), [], Permisiva(PrimerPlatilloSintetico + i));
        });
    }

    /// <summary>Catálogo (costo 0.00000, precio 10.00000) de los platillos sintéticos de <see cref="EnsamblePos20RenglonesAsync"/>.</summary>
    public static IReadOnlyDictionary<int, mix4_product_assembly_service.Domain.Calculo.ArticuloCatalogo> CatalogoPlatillosSinteticos(int extras = 17) =>
        Enumerable.Range(PrimerPlatilloSintetico, extras).ToDictionary(
            id => id,
            id => new mix4_product_assembly_service.Domain.Calculo.ArticuloCatalogo(
                id, $"Platillo sintetico {id}", new Monto(0m), new Monto(10m)));

    private static void AgregarRenglones1052(EnsamblePos ensamblePos)
    {
        ensamblePos.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(4),
            [new("GUARNICION_1", EnsamblePos1052.PorcionEnsalada), new("BEBIDA", EnsamblePos1052.Limonada),
             new("PAN_16", EnsamblePos1052.PanConAjo)],
            Permisiva(EnsamblePos1052.Pollo, ("GUARNICION_1", EnsamblePos1052.PorcionEnsalada),
                ("BEBIDA", EnsamblePos1052.Limonada), ("PAN_16", EnsamblePos1052.PanConAjo)));

        ensamblePos.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(2),
            [new("GUARNICION_1", EnsamblePos1052.PorcionEnsalada), new("BEBIDA", EnsamblePos1052.JugoPapaya),
             new("PAN_16", EnsamblePos1052.PanSinMantequilla)],
            Permisiva(EnsamblePos1052.Pollo, ("GUARNICION_1", EnsamblePos1052.PorcionEnsalada),
                ("BEBIDA", EnsamblePos1052.JugoPapaya), ("PAN_16", EnsamblePos1052.PanSinMantequilla)));

        ensamblePos.AgregarRenglon(EnsamblePos1052.Chuleta, new Cantidad(2),
            [new("GUARNICION_1", EnsamblePos1052.Arroz), new("GUARNICION_2", EnsamblePos1052.EnsaladaMixta),
             new("BEBIDA_FRIA", EnsamblePos1052.Limonada), new("PAN_14", EnsamblePos1052.PanConAjo),
             new("PAN_16", EnsamblePos1052.PanConMantequilla)],
            Permisiva(EnsamblePos1052.Chuleta, ("GUARNICION_1", EnsamblePos1052.Arroz),
                ("GUARNICION_2", EnsamblePos1052.EnsaladaMixta), ("BEBIDA_FRIA", EnsamblePos1052.Limonada),
                ("PAN_14", EnsamblePos1052.PanConAjo), ("PAN_16", EnsamblePos1052.PanConMantequilla)));
    }

    /// <summary>
    /// Ensamble de un solo renglón: Pollo a la Plancha ×6 sin opciones (caso de descuadre: con una
    /// fórmula sintética de 6 unidades). Mismo encabezado que <see cref="EnsamblePos1052Async"/>.
    /// </summary>
    public static async Task<int> EnsambleSoloPolloAsync(
        string connectionString, int idBodega, string idUsuario, int? idDestino)
    {
        var ensamblePos = Encabezado(idBodega, idUsuario, idDestino);
        return await GuardarAsync(connectionString, ensamblePos,
            d => d.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(6), [], Permisiva(EnsamblePos1052.Pollo)));
    }

    private static EnsamblePos Encabezado(int idBodega, string idUsuario, int? idDestino)
    {
        var ensamblePos = EnsamblePos.Crear(idBodega, idUsuario, FechaEnsamblePos);
        ensamblePos.CambiarEncabezado(Motivo.De(43), "Almuerzo personal turno mañana",
            idDestino.HasValue ? new BodegaDestino(idDestino.Value) : null);
        return ensamblePos;
    }

    /// <summary>Configuración que permite exactamente las opciones indicadas (plato fuerte con fórmula).</summary>
    private static ConfiguracionPlatillo Permisiva(int idPlatillo, params (string Tipo, int IdArticulo)[] opciones) =>
        new(idPlatillo, true, opciones.Length == 0
            ? new Dictionary<string, IReadOnlySet<int>> { ["GUARNICION_1"] = new HashSet<int> { 0 } }
            : opciones.ToDictionary(
                o => o.Tipo, o => (IReadOnlySet<int>)new HashSet<int> { o.IdArticulo }, StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Guarda el ensamble y, ya con su <c>IdEnsamble</c>, agrega los renglones y guarda otra vez: antes de existir en la
    /// base el agregado numera los renglones en memoria y el identity de la tabla lo rechazaría.
    /// </summary>
    private static async Task<int> GuardarAsync(
        string connectionString, EnsamblePos ensamblePos, Action<EnsamblePos>? agregarRenglones)
    {
        var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(connectionString, o =>
            {
                o.UseCompatibilityLevel(130);
                o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
            })
            .Options;

        await using var db = new EnsambleCafDbContext(options);
        db.EnsamblesPos.Add(ensamblePos);
        await db.SaveChangesAsync();

        if (agregarRenglones is not null)
        {
            agregarRenglones(ensamblePos);
            await db.SaveChangesAsync();
        }

        return ensamblePos.IdEnsamblePos;
    }

    private static async Task SembrarAsync(
        string connectionString, int idBodega, IReadOnlyDictionary<int, Cantidad> materiasPrimas,
        IEnumerable<int>? destinosALimpiar)
    {
        var entidades = new List<int> { idBodega };
        entidades.AddRange(destinosALimpiar ?? [Gth, IdDestinoTienda]);

        // Los ids son enteros propios de la prueba: se concatenan solo para armar las listas IN.
        var enEntidades = string.Join(",", entidades.Distinct());
        var enArticulos = string.Join(",", IdsMateriasPrimas.Concat(IdsItems).Distinct());

        await using var conn = new SqlConnection(connectionString);
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        await using (var borrar = new SqlCommand(
            $"DELETE FROM dbo.Inv_Existencias WHERE IdEntidad IN ({enEntidades}) AND IdArticulo IN ({enArticulos});",
            conn, tx))
            await borrar.ExecuteNonQueryAsync();

        var filas = materiasPrimas.Select(m => (Id: m.Key, Cantidad: m.Value.Valor))
            .Concat(IdsItems.Where(id => !materiasPrimas.ContainsKey(id)).Select(id => (Id: id, Cantidad: 0.00000m)));

        foreach (var (idArticulo, cantidad) in filas)
        {
            await using var insertar = new SqlCommand(
                "INSERT INTO dbo.Inv_Existencias (IdEntidad, IdArticulo, Cantidad) VALUES (@e, @a, @c);", conn, tx);
            insertar.Parameters.AddWithValue("@e", idBodega);
            insertar.Parameters.AddWithValue("@a", idArticulo);
            insertar.Parameters.Add(new SqlParameter("@c", System.Data.SqlDbType.Decimal)
                { Precision = 18, Scale = 5, Value = cantidad });
            await insertar.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
    }
}
