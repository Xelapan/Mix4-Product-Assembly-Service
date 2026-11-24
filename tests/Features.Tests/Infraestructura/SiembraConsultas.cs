using System.Net.Http.Headers;
using Domain.Tests.Datos;
using Microsoft.Data.SqlClient;
using Shouldly;

namespace Features.Tests.Infraestructura;

/// <summary>Los cuatro ids de movimiento de un ensamble aplicado (egreso 23, ingreso 22, recepción 50, entrega 51).</summary>
public sealed record MovimientosSembrados(int IdEgreso, int IdIngreso, int IdRecepcion, int IdEntrega);

/// <summary>
/// Ids generados por <see cref="SiembraConsultas"/>. Los nombres «1052», «1048» y «1057» son los del ensamble de
/// referencia; los ids reales los asigna el identity de <c>Pro_EnsambleCaf</c>.
/// </summary>
public sealed record EscenarioConsultas(
    int Id1052, MovimientosSembrados Movimientos1052,
    int Id1048, MovimientosSembrados Movimientos1048,
    int Id1057,
    int IdParqueCentral, MovimientosSembrados MovimientosParqueCentral,
    int IdDestinoTienda,
    int IdEnsamblePosDestinoCodigoMinuscula, int IdEnsamblePosDestinoSinCodigo);

/// <summary>
/// Siembra única de la colección «Consultas»:
/// (a) el <b>1052</b> con el dominio y aplicado por <c>POST /api/ensambles/pos/{id}/aplicar</c> con el
/// reloj fijo; (b) <b>«1048»</b> aplicado, motivo 46, 5 renglones, 07:55; (c) <b>«1057»</b> borrador, motivo 43,
/// 2 renglones, 16:10, de otro usuario; (d) un ensamble aplicado de Parque Central (269); (e) filas de
/// <c>aspnet_Users</c>. Todo lo que no es el 1052 va por SQL, porque no hay endpoint que lo cree con esas fechas.
/// </summary>
internal static class SiembraConsultas
{
    public const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;

    /// <summary>Destinos solo de esta siembra: uno con código en minúscula y espacios, otro sin código.</summary>
    public const int IdDestinoCodigoMinuscula = 99951, IdDestinoSinCodigo = 99952;

    /// <summary>Usuario del 1057: sin token de prueba, solo existe como fila de <c>aspnet_Users</c> y del ensamble.</summary>
    public const string UsuarioCajero2Id = "d4444444-4444-4444-4444-444444444444";

    public const string NombreUsuarioA = "cajero.esperanza", NombreCajero2 = "cajero2.esperanza";

    private static readonly DateTime Fecha1052 = new(2026, 10, 26, 12, 40, 0);
    private static readonly DateTime Fecha1048 = new(2026, 10, 26, 7, 55, 0);
    private static readonly DateTime Fecha1057 = new(2026, 10, 26, 16, 10, 0);
    private static readonly DateTime FechaParque = new(2026, 10, 26, 9, 30, 0);
    private static readonly DateTime FechaDestinosSinFormato = new(2026, 10, 20, 10, 0, 0);

    public static async Task<EscenarioConsultas> SembrarAsync(BaseDatos004Fixture fixture, ApiFactoryConsultas factory)
    {
        var cs = fixture.ConnectionString;

        // (e) Usuarios de Mix3 (el usuario B de 269 queda sin fila a propósito).
        await InsertarUsuarioAsync(cs, Guid.Parse(TokenPruebas.UsuarioAId), NombreUsuarioA);
        await InsertarUsuarioAsync(cs, Guid.Parse(UsuarioCajero2Id), NombreCajero2);

        // (a) 1052: existencias «Antes», ensamble con el dominio y aplicado por el endpoint de aplicar.
        await InsertarMateriasPrimasAsync(cs);
        await NombrarJugoPapayaAsync(cs);
        await SembrarTiposOpcionDel1052Async(cs);
        await Siembra1052.ExistenciasEsperanzaAsync(cs);
        var id1052 = await Siembra1052.EnsamblePos1052Async(cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await FijarFechaAsync(cs, id1052, Fecha1052);

        using (var client = factory.CreateClient())
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
            var respuesta = await client.AplicarAsync(id1052);
            respuesta.IsSuccessStatusCode.ShouldBeTrue(
                $"No se pudo aplicar el 1052 de la siembra: {(int)respuesta.StatusCode} {await respuesta.Content.ReadAsStringAsync()}");
        }

        var ensamblePos1052 = await ConsultasAplicar.EnsamblePosAsync(cs, id1052);
        var movimientos1052 = new MovimientosSembrados(
            ensamblePos1052.IdEgreso!.Value, ensamblePos1052.IdIngreso!.Value,
            ensamblePos1052.IdRecepcion!.Value, ensamblePos1052.IdEntrega!.Value);

        // Destino distinto de GTH para los demás ensambles aplicados (el filtro por destino 70373 debe dejar solo el 1052).
        var entidades = await Siembra1052.EntidadesAsync(cs);

        // (b) «1048»: aplicado, Capacitaciones, 5 renglones, 07:55, costo 61.40000.
        var id1048 = await InsertarEnsamblePosAsync(cs, new EnsamblePosSql(
            Esperanza, entidades.DestinoTienda, Fecha1048, TokenPruebas.UsuarioAId, Aplicado: true,
            IdMotivo: 46, Observaciones: "Taller servicio al cliente"));
        await InsertarRenglonesAsync(cs, id1048,
            [(EnsamblePos1052.Pollo, 1m), (EnsamblePos1052.Chuleta, 2m), (EnsamblePos1052.PorcionEnsalada, 3m),
             (EnsamblePos1052.Arroz, 4m), (EnsamblePos1052.EnsaladaMixta, 5m)]);
        var movimientos1048 = await InsertarMovimientosAsync(cs, id1048, Esperanza, entidades.DestinoTienda,
            Fecha1048, TokenPruebas.UsuarioAId, totalCosto: 61.40000m, "Capacitaciones - Taller servicio al cliente");

        // (c) «1057»: borrador, Consumo Personal, 2 renglones, 16:10, del cajero 2.
        var id1057 = await InsertarEnsamblePosAsync(cs, new EnsamblePosSql(
            Esperanza, null, Fecha1057, UsuarioCajero2Id, Aplicado: false, IdMotivo: 43, Observaciones: null));
        await InsertarRenglonesAsync(cs, id1057, [(EnsamblePos1052.Pollo, 2m), (EnsamblePos1052.Chuleta, 1m)]);

        // (d) Parque Central: aplicado, del usuario B (sin fila en aspnet_Users).
        var idParque = await InsertarEnsamblePosAsync(cs, new EnsamblePosSql(
            ParqueCentral, entidades.DestinoTienda, FechaParque, TokenPruebas.UsuarioBId, Aplicado: true,
            IdMotivo: 43, Observaciones: "Almuerzo Parque Central"));
        await InsertarRenglonesAsync(cs, idParque, [(EnsamblePos1052.Pollo, 2m)]);
        var movimientosParque = await InsertarMovimientosAsync(cs, idParque, ParqueCentral, entidades.DestinoTienda,
            FechaParque, TokenPruebas.UsuarioBId, totalCosto: 18.39096m, "Consumo Personal - Almuerzo Parque Central");

        // (f) Dos borradores del 20/10 con destinos cuyo código llega sin formato (minúscula y espacios) o no existe.
        await SembrarDestinosSinFormatoAsync(cs);
        var idConCodigoMinuscula = await InsertarEnsamblePosAsync(cs, new EnsamblePosSql(
            Esperanza, IdDestinoCodigoMinuscula, FechaDestinosSinFormato, TokenPruebas.UsuarioAId, Aplicado: false,
            IdMotivo: 43, Observaciones: null));
        var idSinCodigo = await InsertarEnsamblePosAsync(cs, new EnsamblePosSql(
            Esperanza, IdDestinoSinCodigo, FechaDestinosSinFormato.AddHours(1), TokenPruebas.UsuarioAId, Aplicado: false,
            IdMotivo: 43, Observaciones: null));

        return new EscenarioConsultas(
            id1052, movimientos1052, id1048, movimientos1048, id1057,
            idParque, movimientosParque, entidades.DestinoTienda,
            idConCodigoMinuscula, idSinCodigo);
    }

    private sealed record EnsamblePosSql(
        int IdBodega, int? IdDestino, DateTime Fecha, string IdUsuario, bool Aplicado, int IdMotivo, string? Observaciones);

    /// <summary>
    /// Da de alta en <c>Gen_Articulo</c> las 14 materias primas del 1052 (<c>mix3-minimo.sql</c> solo trae platillos y
    /// opciones): la consulta de materias primas toma el nombre del artículo de esa tabla. Los nombres son los de la
    /// fórmula del 1052 en <see cref="EnsamblePos1052.Formulaciones"/>.
    /// </summary>
    private static async Task InsertarMateriasPrimasAsync(string cs)
    {
        var materias = EnsamblePos1052.Formulaciones.Values
            .SelectMany(f => f.Insumos)
            .Where(i => EnsamblePos1052.ExistenciasEsperanza.ContainsKey(i.IdArticulo))
            .GroupBy(i => i.IdArticulo)
            .Select(g => (IdArticulo: g.Key, g.First().Nombre));

        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        foreach (var (idArticulo, nombre) in materias)
        {
            await using var cmd = new SqlCommand("""
                IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = @id)
                    INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, Costo, Precio)
                    VALUES (@id, CAST(@id AS varchar(50)), @nombre, 0, 0);
                """, conn);
            cmd.Parameters.AddWithValue("@id", idArticulo);
            cmd.Parameters.AddWithValue("@nombre", nombre);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    /// <summary>
    /// <c>mix3-minimo.sql</c> llama «Horchata» al artículo 6608, pero en el ensamble 1052 es «Jugo Papaya»: se corrige solo
    /// en el contenedor de esta colección para que el detalle muestre el nombre del ensamble.
    /// </summary>
    private static async Task NombrarJugoPapayaAsync(string cs)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "UPDATE dbo.Gen_Articulo SET Nombre = @n WHERE IdArticulo = @id;", conn);
        cmd.Parameters.AddWithValue("@n", "Jugo Papaya");
        cmd.Parameters.AddWithValue("@id", EnsamblePos1052.JugoPapaya);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// El 1052 guarda tipos de opción simbólicos (<c>GUARNICION_1</c>, <c>BEBIDA</c>…), mientras que <c>mix3-minimo.sql</c>
    /// solo trae tipos con GUID. Para que <c>Pos_BusquedaOpcion @TipoBusqueda = 1</c> devuelva el nombre de esos tipos para
    /// Pollo a la Plancha y Chuleta, se dan de alta (solo en este contenedor) los tipos y una opción por (platillo, tipo).
    /// Los alias de artículo son los de <c>Gen_Articulo</c> de <c>mix3-minimo.sql</c>.
    /// </summary>
    private static async Task SembrarTiposOpcionDel1052Async(string cs)
    {
        const string aliasPollo = "615529db-e0c5-485c-be10-6255c1baac75";
        const string aliasChuleta = "da8b87f4-aaec-45b6-a050-50122b6fadac";
        const string aliasOpcion = "a0b27b99-c491-11e2-a2ad-002719b373e4"; // Porcion ensalada mixta (cualquier artículo con alias)

        (string Id, string Nombre)[] tipos =
        [
            ("GUARNICION_1", "Guarnicion 1"), ("GUARNICION_2", "Guarnicion 2"), ("BEBIDA", "Bebida"),
            ("BEBIDA_FRIA", "Bebida fria"), ("PAN_14", "Pan 14"), ("PAN_16", "Pan 16")
        ];
        (string Padre, string Tipo)[] opciones =
        [
            (aliasPollo, "GUARNICION_1"), (aliasPollo, "BEBIDA"), (aliasPollo, "PAN_16"),
            (aliasChuleta, "GUARNICION_1"), (aliasChuleta, "GUARNICION_2"), (aliasChuleta, "BEBIDA_FRIA"),
            (aliasChuleta, "PAN_14"), (aliasChuleta, "PAN_16")
        ];

        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        foreach (var (id, nombre) in tipos)
        {
            await using var cmd = new SqlCommand(
                "INSERT INTO dbo.Pos_OpcionTipo (idopciontipo, nombre, debaja) VALUES (@id, @n, NULL);", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@n", nombre);
            await cmd.ExecuteNonQueryAsync();
        }

        var numero = 0;
        foreach (var (padre, tipo) in opciones)
        {
            await using var cmd = new SqlCommand("""
                INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja)
                VALUES (@id, @padre, @tipo, @articulo, NULL);
                """, conn);
            cmd.Parameters.AddWithValue("@id", $"C005-{++numero}");
            cmd.Parameters.AddWithValue("@padre", padre);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.Parameters.AddWithValue("@articulo", aliasOpcion);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static async Task SembrarDestinosSinFormatoAsync(string cs)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
            VALUES (@minuscula, '  gth-b ', 'Destino con codigo en minuscula', 19, 1, NULL, NULL),
                   (@sinCodigo, NULL, 'Destino sin codigo', 19, 1, NULL, NULL);
            """, conn);
        cmd.Parameters.AddWithValue("@minuscula", IdDestinoCodigoMinuscula);
        cmd.Parameters.AddWithValue("@sinCodigo", IdDestinoSinCodigo);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task InsertarUsuarioAsync(string cs, Guid userId, string userName)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "INSERT INTO dbo.aspnet_Users (UserId, UserName) VALUES (@id, @n);", conn);
        cmd.Parameters.AddWithValue("@id", userId);
        cmd.Parameters.AddWithValue("@n", userName);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Fija <c>Fecha</c> del ensamble (el endpoint de aplicar no la cambia; la siembra del 1052 usa otro día).</summary>
    private static async Task FijarFechaAsync(string cs, int idEnsamblePos, DateTime fecha)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("UPDATE dbo.Pro_EnsambleCaf SET Fecha = @f WHERE IdDocumento = @id;", conn);
        cmd.Parameters.AddWithValue("@f", fecha);
        cmd.Parameters.AddWithValue("@id", idEnsamblePos);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Inserta el ensamble (estado 0 o 1); los movimientos se enlazan después con <see cref="InsertarMovimientosAsync"/>.</summary>
    private static async Task<int> InsertarEnsamblePosAsync(string cs, EnsamblePosSql d)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            INSERT INTO dbo.Pro_EnsambleCaf (IdBodega, IdDestino, Fecha, IdUsuario, Estado, IdMotivo, Observaciones, FechaAplicado)
            OUTPUT INSERTED.IdDocumento
            VALUES (@bodega, @destino, @fecha, @usuario, @estado, @motivo, @obs, @aplicado);
            """, conn);
        cmd.Parameters.AddWithValue("@bodega", d.IdBodega);
        cmd.Parameters.AddWithValue("@destino", (object?)d.IdDestino ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@fecha", d.Fecha);
        cmd.Parameters.AddWithValue("@usuario", d.IdUsuario);
        cmd.Parameters.AddWithValue("@estado", (byte)(d.Aplicado ? 1 : 0));
        cmd.Parameters.AddWithValue("@motivo", d.IdMotivo);
        cmd.Parameters.AddWithValue("@obs", (object?)d.Observaciones ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@aplicado", d.Aplicado ? d.Fecha : DBNull.Value);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task InsertarRenglonesAsync(
        string cs, int idEnsamblePos, IReadOnlyList<(int IdPlatillo, decimal Cantidad)> renglones)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();
        foreach (var (idPlatillo, cantidad) in renglones)
        {
            await using var cmd = new SqlCommand("""
                INSERT INTO dbo.Pro_EnsambleCafDetalle (IdDocumento, IdPlatillo, Cantidad, Firma)
                VALUES (@doc, @platillo, @cantidad, @firma);
                """, conn);
            cmd.Parameters.AddWithValue("@doc", idEnsamblePos);
            cmd.Parameters.AddWithValue("@platillo", idPlatillo);
            cmd.Parameters.Add(new SqlParameter("@cantidad", System.Data.SqlDbType.Decimal)
                { Precision = 18, Scale = 5, Value = cantidad });
            cmd.Parameters.AddWithValue("@firma", $"{idPlatillo}|");
            await cmd.ExecuteNonQueryAsync();
        }
    }

    /// <summary>
    /// Inserta egreso 23, ingreso 22, recepción 50 y entrega 51 con la forma que escribe aplicar (bodega/entidad de cada
    /// uno), el ensamble en <c>Pro_Ensamble</c> y enlaza los cinco ids en el ensamble. Todos con el mismo
    /// <paramref name="totalCosto"/>.
    /// </summary>
    private static async Task<MovimientosSembrados> InsertarMovimientosAsync(
        string cs, int idEnsamblePos, int idCafeteria, int idDestino, DateTime fecha, string idUsuario,
        decimal totalCosto, string observacion)
    {
        await using var conn = new SqlConnection(cs);
        await conn.OpenAsync();

        async Task<int> Mov(int tipo, int bodega, int entidad)
        {
            await using var cmd = new SqlCommand("""
                INSERT INTO dbo.Inv_Movimiento (Fecha, TotalCosto, TotalPrecio, IdBodega, IdEntidad, IdTipoMov, Estado, Observaciones, IdUsuario)
                OUTPUT INSERTED.IdMovInventario
                VALUES (@fecha, @costo, 0, @bodega, @entidad, @tipo, 1, @obs, @usuario);
                """, conn);
            cmd.Parameters.AddWithValue("@fecha", fecha.Date);
            cmd.Parameters.Add(new SqlParameter("@costo", System.Data.SqlDbType.Decimal)
                { Precision = 18, Scale = 5, Value = totalCosto });
            cmd.Parameters.AddWithValue("@bodega", bodega);
            cmd.Parameters.AddWithValue("@entidad", entidad);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.Parameters.AddWithValue("@obs", $"Ensamble {idEnsamblePos} · {observacion}");
            cmd.Parameters.AddWithValue("@usuario", Guid.Parse(idUsuario));
            return (int)(await cmd.ExecuteScalarAsync())!;
        }

        var egreso = await Mov(23, idCafeteria, idCafeteria);
        var ingreso = await Mov(22, idCafeteria, idCafeteria);
        var recepcion = await Mov(50, idDestino, idCafeteria);
        var entrega = await Mov(51, idCafeteria, idDestino);

        await using var ensamble = new SqlCommand(
            "INSERT INTO dbo.Pro_Ensamble (IdIngreso, IdEgreso) OUTPUT INSERTED.IdEnsamble VALUES (@i, @e);", conn);
        ensamble.Parameters.AddWithValue("@i", ingreso);
        ensamble.Parameters.AddWithValue("@e", egreso);
        var idEnsamble = (int)(await ensamble.ExecuteScalarAsync())!;

        await using var enlazar = new SqlCommand("""
            UPDATE dbo.Pro_EnsambleCaf
            SET IdEgreso = @e, IdIngreso = @i, IdEnsamble = @ens, IdRecepcion = @r, IdEntrega = @t
            WHERE IdDocumento = @doc;
            """, conn);
        enlazar.Parameters.AddWithValue("@e", egreso);
        enlazar.Parameters.AddWithValue("@i", ingreso);
        enlazar.Parameters.AddWithValue("@ens", idEnsamble);
        enlazar.Parameters.AddWithValue("@r", recepcion);
        enlazar.Parameters.AddWithValue("@t", entrega);
        enlazar.Parameters.AddWithValue("@doc", idEnsamblePos);
        await enlazar.ExecuteNonQueryAsync();

        return new MovimientosSembrados(egreso, ingreso, recepcion, entrega);
    }
}
