using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using mix4_product_assembly_service.Domain.Calculo;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

/// <summary>
/// Aplicar el EnsamblePOS, que ahora es enviar a revisión y validar (<c>POST /api/ensambles/pos/{id}/validar</c>) con el
/// ensamble 1052
/// de Cafeteria Esperanza hacia GTH. Contenedor real; los únicos dobles son las
/// fórmulas y el catálogo (el SP no existe en el contenedor). Cada prueba vuelve a sembrar sus existencias y crea su
/// propio ensamble.
/// </summary>
[Collection("Aplicar")]
public class AplicarEnsamblePosTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;

    /// <summary>Existencias esperadas de las 14 materias primas de Esperanza tras aplicar el 1052.</summary>
    private static readonly IReadOnlyDictionary<int, decimal> ExistenciasDespues = new Dictionary<int, decimal>
    {
        [EnsamblePos1052.Pechuga] = 1.68140m, [EnsamblePos1052.Tocino] = 3.62500m,
        [EnsamblePos1052.ChuletaAhumada] = 1.21875m, [EnsamblePos1052.EsenciaLimon] = 5.87375m,
        [EnsamblePos1052.Lechuga] = 7.08125m, [EnsamblePos1052.PanQ050] = 26.00000m,
        [EnsamblePos1052.Tomate] = 3.67830m, [EnsamblePos1052.Aderezo] = 5.39681m,
        [EnsamblePos1052.Relleno] = 0.40625m, [EnsamblePos1052.Cebolla] = 10.59467m,
        [EnsamblePos1052.Aceite] = 2.97636m, [EnsamblePos1052.Zanahoria] = 3.23288m,
        [EnsamblePos1052.ArrozPrecocido] = 27.01517m, [EnsamblePos1052.SalsaVino] = 11.65625m,
    };

    private const string ObservacionMotivo = "Consumo Personal - Almuerzo personal turno mañana";

    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static Task<HttpResponseMessage> Aplicar(HttpClient client, int idEnsamblePos) =>
        client.AplicarAsync(idEnsamblePos);

    private static async Task<JsonElement> Json(HttpResponseMessage respuesta) =>
        JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;

    private static DateTime HoyEnGuatemala() =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Guatemala")).DateTime.Date;

    [Fact]
    public async Task Aplicar_1052_Esperanza_a_GTH_escribe_egreso_ingreso_ensamble_y_mueve_las_existencias()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var observacion = $"Ensamble {idEnsamblePos} · Consumo Personal - Responsable: {AplicarHttp.NombreResponsableValido} - Almuerzo personal turno mañana";

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        var egreso = movimientos.Single(m => m.IdTipoMov == 23);
        egreso.IdBodega.ShouldBe(Esperanza);
        egreso.IdEntidad.ShouldBe(Esperanza);
        egreso.Lineas.ShouldBe(14);
        egreso.TotalCosto.ShouldBe(90.27025m);
        egreso.TotalPrecio.ShouldBe(20.53600m);
        egreso.Estado.ShouldBe(1);
        egreso.IdUsuario.ShouldBe(Guid.Parse(TokenPruebas.RevisorId));
        egreso.Fecha.Date.ShouldBe(HoyEnGuatemala());
        egreso.Observaciones.ShouldBe(observacion);

        var ingreso = movimientos.Single(m => m.IdTipoMov == 22);
        ingreso.IdBodega.ShouldBe(Esperanza);
        ingreso.IdEntidad.ShouldBe(Esperanza);
        ingreso.Lineas.ShouldBe(10);
        ingreso.TotalCosto.ShouldBe(90.27024m);
        ingreso.TotalPrecio.ShouldBe(418.00000m);
        ingreso.Estado.ShouldBe(1);
        ingreso.IdUsuario.ShouldBe(Guid.Parse(TokenPruebas.RevisorId));
        ingreso.Observaciones.ShouldBe(observacion);

        var detalleIngreso = (await ConsultasAplicar.DetalleAsync(Cs, ingreso.IdMovInventario)).ToDictionary(d => d.IdArticulo);
        var pollo = detalleIngreso[EnsamblePos1052.Pollo];
        pollo.Cantidad.ShouldBe(6.00000m);
        pollo.Precio.ShouldBe(39.00000m);
        pollo.Costo.ShouldBe(9.19548m);
        foreach (var id in new[] { EnsamblePos1052.JugoPapaya, EnsamblePos1052.PanSinMantequilla,
                     EnsamblePos1052.EnsaladaMixta, EnsamblePos1052.PanConMantequilla })
            detalleIngreso[id].Costo.ShouldBe(0.00000m);

        var ensamble = (await ConsultasAplicar.EnsamblesDeIngresoAsync(Cs, ingreso.IdMovInventario)).ShouldHaveSingleItem();
        ensamble.IdEgreso.ShouldBe(egreso.IdMovInventario);

        // Existencias de las 14 materias primas de Esperanza tras aplicar
        var existencias = await ConsultasAplicar.ExistenciasAsync(Cs, Esperanza, ExistenciasDespues.Keys);
        foreach (var (id, esperado) in ExistenciasDespues)
            existencias[id].ShouldBe(esperado, $"existencia del artículo {id}");

        var ensamblePos = await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos);
        ensamblePos.Estado.ShouldBe((byte)1);
        ensamblePos.FechaAplicado.ShouldNotBeNull();
        ensamblePos.IdEgreso.ShouldBe(egreso.IdMovInventario);
        ensamblePos.IdIngreso.ShouldBe(ingreso.IdMovInventario);
        ensamblePos.IdEnsamble.ShouldBe(ensamble.IdEnsamble);

        // Recepción 50 en GTH y entrega 51 en la cafetería, con las líneas del ingreso
        var recepcion = movimientos.Single(m => m.IdTipoMov == 50);
        recepcion.IdBodega.ShouldBe(Gth);
        recepcion.IdEntidad.ShouldBe(Esperanza);
        var entrega = movimientos.Single(m => m.IdTipoMov == 51);
        entrega.IdBodega.ShouldBe(Esperanza);
        entrega.IdEntidad.ShouldBe(Gth);
        foreach (var m in new[] { recepcion, entrega })
        {
            m.Lineas.ShouldBe(10);
            m.TotalCosto.ShouldBe(90.27024m);
            m.TotalPrecio.ShouldBe(418.00000m);
            m.Estado.ShouldBe(1);
            m.IdUsuario.ShouldBe(Guid.Parse(TokenPruebas.RevisorId));
            m.Observaciones.ShouldBe(observacion);
            (await ConsultasAplicar.DetalleAsync(Cs, m.IdMovInventario)).ShouldBe(
                await ConsultasAplicar.DetalleAsync(Cs, ingreso.IdMovInventario));
        }

        ensamblePos.IdRecepcion.ShouldBe(recepcion.IdMovInventario);
        ensamblePos.IdEntrega.ShouldBe(entrega.IdMovInventario);

        // Los 10 ítems de Esperanza vuelven a 0.00000 (+ingreso −entrega); en GTH la recepción los ingresa y el movimiento del motivo los consume
        var cantidadesItems = new Dictionary<int, decimal>
        {
            [EnsamblePos1052.Pollo] = 6m, [EnsamblePos1052.Chuleta] = 2m, [EnsamblePos1052.Limonada] = 6m,
            [EnsamblePos1052.PanConAjo] = 6m, [EnsamblePos1052.PorcionEnsalada] = 6m, [EnsamblePos1052.Arroz] = 2m,
            [EnsamblePos1052.JugoPapaya] = 2m, [EnsamblePos1052.PanSinMantequilla] = 2m,
            [EnsamblePos1052.PanConMantequilla] = 2m, [EnsamblePos1052.EnsaladaMixta] = 2m,
        };
        var itemsEsperanza = await ConsultasAplicar.ExistenciasAsync(Cs, Esperanza, cantidadesItems.Keys);
        var itemsGth = await ConsultasAplicar.ExistenciasAsync(Cs, Gth, cantidadesItems.Keys);
        foreach (var (id, cantidad) in cantidadesItems)
        {
            itemsEsperanza[id].ShouldBe(0.00000m, $"existencia en Esperanza del ítem {id}");
            itemsGth[id].ShouldBe(0.00000m, $"existencia en GTH del ítem {id} (cantidad recibida: {cantidad})");
        }

        var json = await Json(respuesta);
        json.GetProperty("idEnsamblePos").GetInt32().ShouldBe(idEnsamblePos);
        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("fechaAplicado").GetDateTime().Date.ShouldBe(HoyEnGuatemala());
        json.GetProperty("idEnsamble").GetInt32().ShouldBe(ensamble.IdEnsamble);

        var jsonEgreso = json.GetProperty("egreso");
        jsonEgreso.GetProperty("idMovInventario").GetInt32().ShouldBe(egreso.IdMovInventario);
        jsonEgreso.GetProperty("tipo").GetInt32().ShouldBe(23);
        jsonEgreso.GetProperty("lineas").GetInt32().ShouldBe(14);
        jsonEgreso.GetProperty("totalCosto").GetDecimal().ShouldBe(90.27025m);
        jsonEgreso.GetProperty("totalPrecio").GetDecimal().ShouldBe(20.53600m);

        var jsonIngreso = json.GetProperty("ingreso");
        jsonIngreso.GetProperty("idMovInventario").GetInt32().ShouldBe(ingreso.IdMovInventario);
        jsonIngreso.GetProperty("tipo").GetInt32().ShouldBe(22);
        jsonIngreso.GetProperty("lineas").GetInt32().ShouldBe(10);
        jsonIngreso.GetProperty("totalCosto").GetDecimal().ShouldBe(90.27024m);
        jsonIngreso.GetProperty("totalPrecio").GetDecimal().ShouldBe(418.00000m);

        foreach (var (nombre, fila, tipo) in new[] { ("recepcion", recepcion, 50), ("entrega", entrega, 51) })
        {
            var jsonMovimiento = json.GetProperty(nombre);
            jsonMovimiento.GetProperty("idMovInventario").GetInt32().ShouldBe(fila.IdMovInventario);
            jsonMovimiento.GetProperty("tipo").GetInt32().ShouldBe(tipo);
            jsonMovimiento.GetProperty("lineas").GetInt32().ShouldBe(10);
            jsonMovimiento.GetProperty("totalCosto").GetDecimal().ShouldBe(90.27024m);
            jsonMovimiento.GetProperty("totalPrecio").GetDecimal().ShouldBe(418.00000m);
        }
    }

    [Fact]
    public async Task Aplicar_con_destino_tienda_registra_recepcion_y_entrega_con_las_lineas_del_ingreso()
    {
        var entidades = await Siembra1052.EntidadesAsync(Cs);
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, entidades.DestinoTienda);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        var ingreso = movimientos.Single(m => m.IdTipoMov == 22);
        var recepcion = movimientos.Single(m => m.IdTipoMov == 50);
        var entrega = movimientos.Single(m => m.IdTipoMov == 51);

        recepcion.IdBodega.ShouldBe(entidades.DestinoTienda);
        recepcion.IdEntidad.ShouldBe(Esperanza);
        entrega.IdBodega.ShouldBe(Esperanza);
        entrega.IdEntidad.ShouldBe(entidades.DestinoTienda);
        var lineasIngreso = await ConsultasAplicar.DetalleAsync(Cs, ingreso.IdMovInventario);
        lineasIngreso.Count.ShouldBe(10);
        (await ConsultasAplicar.DetalleAsync(Cs, recepcion.IdMovInventario)).ShouldBe(lineasIngreso);
        (await ConsultasAplicar.DetalleAsync(Cs, entrega.IdMovInventario)).ShouldBe(lineasIngreso);

        var ensamblePos = await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos);
        ensamblePos.Estado.ShouldBe((byte)1);
        ensamblePos.IdRecepcion.ShouldBe(recepcion.IdMovInventario);
        ensamblePos.IdEntrega.ShouldBe(entrega.IdMovInventario);

        (await ConsultasAplicar.ExistenciasAsync(Cs, entidades.DestinoTienda, [EnsamblePos1052.Pollo]))[EnsamblePos1052.Pollo]
            .ShouldBe(0.00000m);   // recibe 6 y el movimiento del motivo consume 6
    }

    [Theory]
    [InlineData("de baja", "La bodega destino 99931 no es válida o no está permitida.")]
    [InlineData("de tipo no permitido", "La bodega destino 99933 no es válida o no está permitida.")]
    [InlineData("igual a la cafetería", "La bodega destino debe ser distinta de la cafetería de origen.")]
    public async Task Aplicar_con_destino_invalido_responde_422_con_el_motivo_y_no_escribe_nada(string caso, string detalle)
    {
        var entidades = await Siembra1052.EntidadesAsync(Cs);
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var destinoInvalido = caso switch
        {
            "de baja" => entidades.DestinoDeBaja,
            "de tipo no permitido" => entidades.DestinoTipoNoPermitido,
            _ => Esperanza,   // el agregado no lo permite: se fuerza por SQL
        };
        await Siembra1052.FijarDestinoAsync(Cs, idEnsamblePos, destinoInvalido);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString().ShouldBe(detalle);
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_con_motivo_43_escribe_el_movimiento_del_motivo_en_el_destino_despues_de_la_entrega()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        movimientos.Select(m => m.IdTipoMov).ShouldBe([23, 22, 50, 51, 43]);

        var recepcion = movimientos.Single(m => m.IdTipoMov == 50);
        var entrega = movimientos.Single(m => m.IdTipoMov == 51);
        var motivo = movimientos.Single(m => m.IdTipoMov == 43);
        motivo.IdMovInventario.ShouldBeGreaterThan(recepcion.IdMovInventario);
        motivo.IdMovInventario.ShouldBeGreaterThan(entrega.IdMovInventario);
        motivo.IdBodega.ShouldBe(Gth);
        motivo.IdEntidad.ShouldBe(Gth);
        motivo.Lineas.ShouldBe(10);
        motivo.TotalCosto.ShouldBe(90.27024m);
        motivo.TotalPrecio.ShouldBe(418.00000m);
        motivo.Estado.ShouldBe(1);
        motivo.IdUsuario.ShouldBe(Guid.Parse(TokenPruebas.RevisorId));
        motivo.Observaciones.ShouldBe(recepcion.Observaciones);
        (await ConsultasAplicar.DetalleAsync(Cs, motivo.IdMovInventario)).ShouldBe(
            await ConsultasAplicar.DetalleAsync(Cs, recepcion.IdMovInventario));

        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).IdMovimientoMotivo.ShouldBe(motivo.IdMovInventario);

        var jsonMotivo = (await Json(respuesta)).GetProperty("movimientoMotivo");
        jsonMotivo.GetProperty("idMovInventario").GetInt32().ShouldBe(motivo.IdMovInventario);
        jsonMotivo.GetProperty("tipo").GetInt32().ShouldBe(43);
        jsonMotivo.GetProperty("lineas").GetInt32().ShouldBe(10);
        jsonMotivo.GetProperty("totalCosto").GetDecimal().ShouldBe(90.27024m);
        jsonMotivo.GetProperty("totalPrecio").GetDecimal().ShouldBe(418.00000m);
    }

    [Fact]
    public async Task Aplicar_con_un_motivo_de_salida_deja_la_existencia_del_destino_igual_que_antes()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var itemsDelDestino = new[] { EnsamblePos1052.Pollo, EnsamblePos1052.Chuleta, EnsamblePos1052.Limonada };
        foreach (var id in itemsDelDestino)
            await Siembra1052.FijarExistenciaAsync(Cs, Gth, id, 3.00000m);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await Aplicar(client, idEnsamblePos)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var despues = await ConsultasAplicar.ExistenciasAsync(Cs, Gth, itemsDelDestino);
        foreach (var id in itemsDelDestino)
            despues[id].ShouldBe(3.00000m, $"existencia en el destino del ítem {id}");
    }

    [Fact]
    public async Task Aplicar_con_existencia_previa_negativa_en_el_destino_anota_en_la_bitacora_el_movimiento_del_motivo()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        await Siembra1052.FijarExistenciaAsync(Cs, Gth, EnsamblePos1052.Pollo, -1.00000m);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await Aplicar(client, idEnsamblePos)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        var motivo = movimientos.Single(m => m.IdTipoMov == 43);

        // -1 + 6 (recepción) = 5 y 5 - 6 (motivo) = -1
        (await ConsultasAplicar.ExistenciasAsync(Cs, Gth, [EnsamblePos1052.Pollo]))[EnsamblePos1052.Pollo].ShouldBe(-1.00000m);
        var fila = (await ConsultasAplicar.BitacoraAsync(Cs, movimientos.Select(m => m.IdMovInventario)))
            .Single(b => b.IdEntidad == Gth);
        fila.IdMovInventario.ShouldBe(motivo.IdMovInventario);
        fila.IdArticulo.ShouldBe(EnsamblePos1052.Pollo);
        fila.Cantidad.ShouldBe(-1.00000m);
    }

    [Fact]
    public async Task Aplicar_con_otro_motivo_de_la_lista_usa_su_tipo_y_su_nombre_en_la_observacion()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await Siembra1052.FijarMotivoAsync(Cs, idEnsamblePos, 1116);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await Aplicar(client, idEnsamblePos)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        var motivo = movimientos.Single(m => m.IdTipoMov == 1116);
        motivo.IdBodega.ShouldBe(Gth);
        motivo.Observaciones.ShouldBe($"Ensamble {idEnsamblePos} · Control de Calidad DEIN - Responsable: {AplicarHttp.NombreResponsableValido} - Almuerzo personal turno mañana");
        movimientos.Where(m => m.IdTipoMov != 1116).ShouldAllBe(m => m.Observaciones == motivo.Observaciones);
    }

    [Fact]
    public async Task Aplicar_un_ensamble_sin_motivo_responde_422_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await Siembra1052.QuitarMotivoAsync(Cs, idEnsamblePos);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString().ShouldBe("Debe elegir el motivo para aplicar.");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_con_un_motivo_inexistente_responde_422_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await Siembra1052.FijarMotivoAsync(Cs, idEnsamblePos, 999999);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        // El motivo se verifica al aplicar: el envío procede y el ensamble sigue En revisión sin movimientos.
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Si_el_movimiento_del_motivo_falla_no_queda_nada_escrito()
    {
        // El trigger hace fallar solo el detalle del movimiento del motivo (1129), que es el último de la aplicación; EF inserta la cabecera con OUTPUT y no admite triggers en ella.
        await EjecutarAsync("""
            CREATE OR ALTER TRIGGER dbo.trg_falla_movimiento_motivo ON dbo.Inv_MovimientoDetalle AFTER INSERT AS
            IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Inv_Movimiento m ON m.IdMovInventario = i.IdMovInventario WHERE m.IdTipoMov = 1129) THROW 50001, 'fallo forzado del motivo', 1;
            """);
        try
        {
            await Siembra1052.ExistenciasEsperanzaAsync(Cs);
            var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
            await Siembra1052.FijarMotivoAsync(Cs, idEnsamblePos, 1129);
            using var factory = new ApiFactoryAplicar(fixture);
            using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
            var antes = await Verificacion.SumaVerificacionAsync(Cs);

            var respuesta = await Aplicar(client, idEnsamblePos);

            respuesta.StatusCode.ShouldBe(HttpStatusCode.InternalServerError, await respuesta.Content.ReadAsStringAsync());
            (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
            (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos)).ShouldBeEmpty();
            var ensamblePos = await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos);
            // Se revierten los movimientos; el ensamble sigue En revisión, sin ningún movimiento ni número guardado.
        ensamblePos.Estado.ShouldBe((byte)2);
            ensamblePos.IdMovimientoMotivo.ShouldBeNull();
        }
        finally
        {
            await EjecutarAsync("DROP TRIGGER IF EXISTS dbo.trg_falla_movimiento_motivo;");
        }
    }

    [Theory]
    [InlineData("9999999999999")]   // no existe
    [InlineData("7501")]            // entidad de otro tipo
    [InlineData("7500")]            // empleado tipo 8 dado de baja
    [InlineData(AplicarHttp.DpiTipo10)] // el DPI del tipo 10 ya no identifica a nadie
    public async Task Aplicar_con_un_codigo_que_no_es_de_un_empleado_de_alta_responde_422_y_no_escribe_nada(string codigo)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await client.AplicarAsync(idEnsamblePos, codigo);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await respuesta.Content.ReadAsStringAsync()).ShouldNotContain(codigo);
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos)).ShouldBeEmpty();
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_con_un_codigo_valido_guarda_el_id_de_la_entidad_y_responde_el_responsable_sin_el_codigo()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.AplicarAsync(idEnsamblePos, $"  {AplicarHttp.CodigoValido} ");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        (await ConsultasAplicar.IdResponsableAsync(Cs, idEnsamblePos)).ShouldBe(AplicarHttp.IdResponsableValido);
        var responsable = (await Json(respuesta)).GetProperty("responsable");
        responsable.GetProperty("idEntidad").GetInt32().ShouldBe(AplicarHttp.IdResponsableValido);
        responsable.GetProperty("nombre").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);
        responsable.EnumerateObject().Select(p => p.Name).ShouldBe(["idEntidad", "nombre"], ignoreOrder: true);
    }

    [Fact]
    public async Task Aplicar_con_un_codigo_repetido_guarda_la_entidad_de_mayor_id()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.AplicarAsync(idEnsamblePos, "7600");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        (await ConsultasAplicar.IdResponsableAsync(Cs, idEnsamblePos)).ShouldBe(98005);
        (await Json(respuesta)).GetProperty("responsable").GetProperty("idEntidad").GetInt32().ShouldBe(98005);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Aplicar_sin_responsable_guardado_responde_422_al_enviar_y_no_escribe_nada(string? codigo)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await client.AplicarAsync(idEnsamblePos, codigo);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString().ShouldBe("Debe indicar el responsable para enviar a revisión.");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos)).ShouldBeEmpty();
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_sin_codigo_usa_el_responsable_guardado_en_el_borrador()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, idEnsamblePos, 98005);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.AplicarAsync(idEnsamblePos, null);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        (await ConsultasAplicar.IdResponsableAsync(Cs, idEnsamblePos)).ShouldBe(98005);
        (await Json(respuesta)).GetProperty("responsable").GetProperty("idEntidad").GetInt32().ShouldBe(98005);
    }

    [Fact]
    public async Task Aplicar_con_un_codigo_reemplaza_al_responsable_guardado()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, idEnsamblePos, 98005);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.AplicarAsync(idEnsamblePos, AplicarHttp.CodigoValido);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        (await ConsultasAplicar.IdResponsableAsync(Cs, idEnsamblePos)).ShouldBe(AplicarHttp.IdResponsableValido);
    }

    [Fact]
    public async Task Aplicar_con_el_responsable_guardado_dado_de_baja_responde_422_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, idEnsamblePos, 98002);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await client.AplicarAsync(idEnsamblePos, null);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos)).ShouldBeEmpty();
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
        (await ConsultasAplicar.IdResponsableAsync(Cs, idEnsamblePos)).ShouldBe(98002);
    }

    private async Task EjecutarAsync(string sql)
    {
        await using var conn = new Microsoft.Data.SqlClient.SqlConnection(Cs);
        await conn.OpenAsync();
        await using var cmd = new Microsoft.Data.SqlClient.SqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static Dictionary<string, string?> ConfiguracionDeDestinos(string entidades)
    {
        var valores = new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "5",
            ["Destinos:TiposEntidad"] = ""
        };
        if (entidades.Length == 0) valores["Destinos:Entidades"] = "";
        else valores["Destinos:Entidades:0"] = entidades;
        return valores;
    }

    [Fact]
    public async Task Aplicar_con_un_destino_de_la_lista_de_entidades_se_acepta()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture, entidades: ConfiguracionDeDestinos(Gth.ToString()));
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)1);
    }

    [Fact]
    public async Task Aplicar_con_un_destino_retirado_de_la_configuracion_despues_de_encabezar_responde_422_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture, entidades: ConfiguracionDeDestinos(""));
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString().ShouldBe($"La bodega destino {Gth} no es válida o no está permitida.");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_un_ensamble_sin_destino_responde_422_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, idDestino: null);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString().ShouldBe("Debe elegir la bodega destino para aplicar.");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_con_un_item_de_existencia_previa_negativa_registra_la_fila_en_la_bitacora()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        await Siembra1052.FijarExistenciaAsync(Cs, Esperanza, EnsamblePos1052.Pollo, -1.00000m);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        var entrega = movimientos.Single(m => m.IdTipoMov == 51);

        // −1 + 6 (ingreso) = 5 y 5 − 6 (entrega) = −1
        (await ConsultasAplicar.ExistenciasAsync(Cs, Esperanza, [EnsamblePos1052.Pollo]))[EnsamblePos1052.Pollo]
            .ShouldBe(-1.00000m);

        var fila = (await ConsultasAplicar.BitacoraAsync(Cs, movimientos.Select(m => m.IdMovInventario))).ShouldHaveSingleItem();
        fila.IdMovInventario.ShouldBe(entrega.IdMovInventario);
        fila.IdArticulo.ShouldBe(EnsamblePos1052.Pollo);
        fila.IdEntidad.ShouldBe(Esperanza);
        fila.Cantidad.ShouldBe(-1.00000m);
        fila.FechaOperacion.Date.ShouldBe(HoyEnGuatemala());
    }

    [Fact]
    public async Task Aplicar_sin_saldos_negativos_no_escribe_en_la_bitacora()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await Aplicar(client, idEnsamblePos)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        (await ConsultasAplicar.BitacoraAsync(Cs, movimientos.Select(m => m.IdMovInventario))).ShouldBeEmpty();
    }

    [Fact]
    public async Task Los_totales_de_los_cinco_movimientos_son_la_suma_redondeada_de_su_detalle()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await Aplicar(client, idEnsamblePos)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        movimientos.Count.ShouldBe(5);
        foreach (var m in movimientos)
        {
            var (costo, precio) = await ConsultasAplicar.TotalesDeDetalleAsync(Cs, m.IdMovInventario);
            m.TotalCosto.ShouldBe(costo, $"TotalCosto del tipo {m.IdTipoMov}");
            m.TotalPrecio.ShouldBe(precio, $"TotalPrecio del tipo {m.IdTipoMov}");
        }

        var egreso = movimientos.Single(m => m.IdTipoMov == 23);
        egreso.TotalCosto.ShouldBe(90.27025m);
        egreso.TotalPrecio.ShouldBe(20.53600m);
        foreach (var m in movimientos.Where(m => m.IdTipoMov != 23))
        {
            m.TotalCosto.ShouldBe(90.27024m);
            m.TotalPrecio.ShouldBe(418.00000m);
        }
    }

    [Fact]
    public async Task Aplicar_1052_en_Parque_Central_sin_Pan_responde_422_con_el_faltante_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasParqueCentralAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, ParqueCentral, TokenPruebas.UsuarioBId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioB());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        var json = await Json(respuesta);
        json.GetProperty("detail").GetString().ShouldBe("faltan 24.00000 Pan Q0.50");
        var faltante = json.GetProperty("faltantes").EnumerateArray().ShouldHaveSingleItem();
        faltante.GetProperty("idArticulo").GetInt32().ShouldBe(6374);
        faltante.GetProperty("unidad").GetString().ShouldBe("unidad");
        faltante.GetProperty("requerido").GetDecimal().ShouldBe(24.00000m);
        faltante.GetProperty("existencia").GetDecimal().ShouldBe(0.00000m);
        faltante.GetProperty("falta").GetDecimal().ShouldBe(24.00000m);

        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        // La existencia no se exige al enviar: el ensamble queda En revisión y el faltante se informa al validar.
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Aplicar_con_un_item_en_error_de_configuracion_responde_422_con_el_motivo_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture, reemplazosFormulas: new Dictionary<int, FormulacionArticulo>
        {
            [EnsamblePos1052.Pollo] = new(FormulasAutorizadas: 2, Insumos: []),
        });
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString()
            .ShouldContain("el artículo Pollo a la Plancha tiene 2 fórmulas autorizadas");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_con_el_costo_formulado_descuadrado_responde_422_con_el_motivo_y_no_escribe_nada()
    {
        // Pollo ×6 con un único insumo de monto 0.00003: costo unitario A5(0.00003 / 6) = 0.00001, ingreso 0.00006
        // contra egreso 0.00003; diferencia 0.00003 > tolerancia 0.00001 (verificado en DescuadreAplicacionTests).
        const int insumoSintetico = 80050;
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        await Siembra1052.FijarExistenciaAsync(Cs, Esperanza, insumoSintetico, 100.00000m);
        var idEnsamblePos = await Siembra1052.EnsambleSoloPolloAsync(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture, reemplazosFormulas: new Dictionary<int, FormulacionArticulo>
        {
            [EnsamblePos1052.Pollo] = Fabrica.Formula(Fabrica.Insumo(insumoSintetico, "insumo sintetico", 0.00001m, 3.00000m)),
        });
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString()
            .ShouldContain("el costo formulado no cuadra con las materias primas");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_un_ensamble_sin_renglones_responde_422_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth, conRenglones: false);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString().ShouldContain("renglones");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Aplicar_dos_ensambles_en_paralelo_con_Pan_para_uno_solo_aplica_uno_y_rechaza_el_otro_por_faltante()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs, panQ050: 30.00000m);
        var idA = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var idB = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var clienteA = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        using var clienteB = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        var ensamblesAntes = await ConsultasAplicar.ContarEnsamblesAsync(Cs);

        var respuestas = await Task.WhenAll(Aplicar(clienteA, idA), Aplicar(clienteB, idB));

        respuestas.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1,
            string.Join(" | ", await Task.WhenAll(respuestas.Select(r => r.Content.ReadAsStringAsync()))));
        var rechazada = respuestas.Single(r => r.StatusCode != HttpStatusCode.OK);
        rechazada.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await rechazada.Content.ReadAsStringAsync());

        var faltante = (await Json(rechazada)).GetProperty("faltantes").EnumerateArray().ShouldHaveSingleItem();
        faltante.GetProperty("idArticulo").GetInt32().ShouldBe(EnsamblePos1052.PanQ050);
        faltante.GetProperty("unidad").GetString().ShouldBe("unidad");
        faltante.GetProperty("requerido").GetDecimal().ShouldBe(24.00000m);
        faltante.GetProperty("existencia").GetDecimal().ShouldBe(6.00000m);
        faltante.GetProperty("falta").GetDecimal().ShouldBe(18.00000m);

        (await ConsultasAplicar.ExistenciasAsync(Cs, Esperanza, [EnsamblePos1052.PanQ050]))[EnsamblePos1052.PanQ050]
            .ShouldBe(6.00000m);

        // Un solo juego de movimientos entre los dos ensambles
        var movimientos = (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idA))
            .Concat(await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idB)).ToList();
        movimientos.Count(m => m.IdTipoMov == 23).ShouldBe(1);
        movimientos.Count(m => m.IdTipoMov == 22).ShouldBe(1);
        (await ConsultasAplicar.ContarEnsamblesAsync(Cs)).ShouldBe(ensamblesAntes + 1);

        var estados = new[] { (await ConsultasAplicar.EnsamblePosAsync(Cs, idA)).Estado,
                              (await ConsultasAplicar.EnsamblePosAsync(Cs, idB)).Estado };
        // El que se aplicó queda Aplicado (1); el que no tuvo existencia sigue En revisión (2), a la espera de otro intento.
        estados.OrderBy(e => e).ShouldBe([(byte)1, (byte)2]);
    }

    [Fact]
    public async Task Aplicar_el_mismo_ensamble_100_veces_en_paralelo_aplica_una_sola_vez()
    {
        // Pan Q0.50 en 50: alcanza para dos aplicaciones, así que solo el control de «una aplicación por ensamble»
        // (y no el faltante) impide que una segunda solicitud que ya cargó el ensamble en borrador también aplique.
        await Siembra1052.ExistenciasEsperanzaAsync(Cs, panQ050: 50.00000m);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        var clientes = Enumerable.Range(0, 100).Select(_ => Cliente(factory, TokenPruebas.GenerarTokenUsuarioA())).ToList();
        var ensamblesAntes = await ConsultasAplicar.ContarEnsamblesAsync(Cs);

        var respuestas = await Task.WhenAll(clientes.Select(c => Aplicar(c, idEnsamblePos)));

        var codigos = respuestas.GroupBy(r => r.StatusCode).ToDictionary(g => g.Key, g => g.Count());
        var resumen = string.Join(", ", codigos.Select(c => $"{(int)c.Key}: {c.Value}"));
        codigos.GetValueOrDefault(HttpStatusCode.OK).ShouldBe(1, $"códigos obtenidos: {resumen}");
        codigos.GetValueOrDefault(HttpStatusCode.UnprocessableEntity).ShouldBe(99, $"códigos obtenidos: {resumen}");

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, idEnsamblePos);
        movimientos.Count.ShouldBe(5);
        foreach (var tipo in new[] { 23, 22, 50, 51, 43 })
            movimientos.Count(m => m.IdTipoMov == tipo).ShouldBe(1, $"movimientos tipo {tipo}");
        (await ConsultasAplicar.ContarEnsamblesAsync(Cs)).ShouldBe(ensamblesAntes + 1);

        var existencias = await ConsultasAplicar.ExistenciasAsync(Cs, Esperanza, ExistenciasDespues.Keys);
        foreach (var (id, esperado) in ExistenciasDespues.Where(e => e.Key != EnsamblePos1052.PanQ050))
            existencias[id].ShouldBe(esperado, $"existencia del artículo {id}");
        // Con Pan Q0.50 inicial en 50, 26.00000 es la existencia de una sola aplicación.
        existencias[EnsamblePos1052.PanQ050].ShouldBe(26.00000m);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)1);
    }

    [Fact]
    public async Task Aplicar_dos_veces_seguidas_rechaza_la_segunda_sin_escribir_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await Aplicar(client, idEnsamblePos)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var tras1 = await Verificacion.SumaVerificacionAsync(Cs);

        var segunda = await Aplicar(client, idEnsamblePos);

        segunda.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, await segunda.Content.ReadAsStringAsync());
        (await Json(segunda)).GetProperty("detail").GetString().ShouldBe("El ensamble ya fue aplicado y no se puede modificar.");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(tras1);
    }

    [Fact]
    public async Task Aplicar_sin_token_responde_401_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = factory.CreateClient();
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
    }

    [Fact]
    public async Task Aplicar_un_ensamble_de_otra_bodega_responde_404_y_no_escribe_nada()
    {
        // El usuario B solo tiene la bodega 269: el ensamble de Esperanza (59) le es invisible.
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenUsuarioB());
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await Aplicar(client, idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound, await respuesta.Content.ReadAsStringAsync());
        (await Json(respuesta)).GetProperty("detail").GetString().ShouldBe($"El ensamble {idEnsamblePos} no fue encontrado.");
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)0);
    }

    [Fact]
    public async Task Validar_con_un_UserMix3Id_que_no_es_Guid_responde_403_y_no_escribe_nada()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var ahora = DateTime.Now;
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, idEnsamblePos, ahora, ahora.Date.AddDays(1).AddHours(18));
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarToken("no-es-guid", "x", null, TokenPruebas.RolRevision));
        var antes = await Verificacion.SumaVerificacionAsync(Cs);

        var respuesta = await client.ValidarAsync(idEnsamblePos);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.Forbidden, await respuesta.Content.ReadAsStringAsync());
        (await Verificacion.SumaVerificacionAsync(Cs)).ShouldBe(antes);
        (await ConsultasAplicar.EnsamblePosAsync(Cs, idEnsamblePos)).Estado.ShouldBe((byte)2);
    }
}
