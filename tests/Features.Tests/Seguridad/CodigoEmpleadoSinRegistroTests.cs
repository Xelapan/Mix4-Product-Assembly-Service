using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Features.Tests.Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;
using Shouldly;
using Xunit;

namespace Features.Tests.Seguridad;

/// <summary>
/// El código de empleado del responsable es un dato personal: no puede quedar en ningún registro (mensajes, estados ni excepciones, de
/// la aplicación ni del framework) ni en el cuerpo de un error. Se captura todo desde el nivel Trace.
/// </summary>
[Collection("Aplicar")]
public class CodigoEmpleadoSinRegistroTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private const string CodigoInexistente = "9999999999999";

    private sealed class RegistroEnMemoria : ILoggerProvider
    {
        public ConcurrentQueue<string> Entradas { get; } = new();

        public ILogger CreateLogger(string categoria) => new Registrador(this, categoria);

        public void Dispose() { }

        private sealed class Registrador(RegistroEnMemoria proveedor, string categoria) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => new Alcance(proveedor, categoria, state);

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) =>
                proveedor.Entradas.Enqueue($"{categoria} | {formatter(state, exception)} | {state} | {exception}");
        }

        private sealed class Alcance : IDisposable
        {
            public Alcance(RegistroEnMemoria proveedor, string categoria, object? estado) =>
                proveedor.Entradas.Enqueue($"{categoria} | alcance | {estado}");

            public void Dispose() { }
        }
    }

    private sealed class FabricaConRegistro(ApiFactoryAplicar origen, RegistroEnMemoria registro) : IDisposable
    {
        private readonly Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> _factory =
            origen.WithWebHostBuilder(b => b.ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.SetMinimumLevel(LogLevel.Trace);
                logging.AddProvider(registro);
                logging.AddFilter<RegistroEnMemoria>(null, LogLevel.Trace);
            }));

        public HttpClient CrearCliente(string? token = null)
        {
            var c = _factory.CreateClient();
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token ?? TokenPruebas.GenerarTokenUsuarioA());
            return c;
        }

        public IServiceProvider Services => _factory.Services;

        public void Dispose() => _factory.Dispose();
    }

    [Theory]
    [InlineData(AplicarHttp.CodigoPrivacidad)]
    [InlineData(CodigoInexistente)]
    public async Task Consultar_el_responsable_no_deja_el_codigo_en_registros_ni_en_errores(string codigo)
    {
        var registro = new RegistroEnMemoria();
        using var origen = new ApiFactoryAplicar(fixture);
        using var factory = new FabricaConRegistro(origen, registro);
        using var client = factory.CrearCliente();

        var respuesta = await client.PostAsJsonAsync("/api/ensambles/catalogos/responsables", new { codigoEmpleado = codigo });

        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(codigo == AplicarHttp.CodigoPrivacidad ? HttpStatusCode.OK : HttpStatusCode.NotFound, cuerpo);
        registro.Entradas.ShouldNotBeEmpty();
        registro.Entradas.ShouldAllBe(e => !e.Contains(codigo));
        if (respuesta.StatusCode != HttpStatusCode.OK)
            cuerpo.ShouldNotContain(codigo);
    }

    [Theory]
    [InlineData(AplicarHttp.CodigoPrivacidad)]
    [InlineData(CodigoInexistente)]
    public async Task Aplicar_no_deja_el_codigo_en_registros_ni_en_errores(string codigo)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(fixture.ConnectionString);
        var idEnsamblePos = await Siembra1052.EnsamblePos1052Async(fixture.ConnectionString, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var registro = new RegistroEnMemoria();
        using var origen = new ApiFactoryAplicar(fixture);
        using var factory = new FabricaConRegistro(origen, registro);
        using var client = factory.CrearCliente();

        var respuesta = await client.AplicarAsync(idEnsamblePos, codigo);

        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(codigo == AplicarHttp.CodigoPrivacidad ? HttpStatusCode.OK : HttpStatusCode.UnprocessableEntity, cuerpo);
        registro.Entradas.ShouldNotBeEmpty();
        registro.Entradas.ShouldAllBe(e => !e.Contains(codigo));
        if (respuesta.StatusCode != HttpStatusCode.OK)
            cuerpo.ShouldNotContain(codigo);
    }

    [Theory]
    [InlineData(AplicarHttp.CodigoPrivacidad)]
    [InlineData(CodigoInexistente)]
    public async Task Guardar_y_crear_no_dejan_el_codigo_en_registros_ni_en_errores(string codigo)
    {
        var registro = new RegistroEnMemoria();
        using var origen = new ApiFactoryAplicar(fixture);
        using var factory = new FabricaConRegistro(origen, registro);
        using var client = factory.CrearCliente();

        var creada = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = Esperanza, codigoEmpleado = codigo });
        var cuerpoCrear = await creada.Content.ReadAsStringAsync();
        var id = await Siembra1052.EnsamblePos1052Async(fixture.ConnectionString, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var guardada = await client.PutAsJsonAsync($"/api/ensambles/pos/{id}/responsable", new { codigoEmpleado = codigo });
        var cuerpoGuardar = await guardada.Content.ReadAsStringAsync();

        registro.Entradas.ShouldNotBeEmpty();
        registro.Entradas.ShouldAllBe(e => !e.Contains(codigo));
        cuerpoCrear.ShouldNotContain(codigo);
        cuerpoGuardar.ShouldNotContain(codigo);
    }

    private async Task<int> BorradorConResponsableDePrivacidadAsync()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(fixture.ConnectionString);
        var id = await Siembra1052.EnsamblePos1052Async(fixture.ConnectionString, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(fixture.ConnectionString, id, 98007);   // el empleado con el código EMP48217
        return id;
    }

    [Fact]
    public async Task Enviar_revisar_y_validar_no_dejan_el_codigo_en_registros_ni_en_respuestas()
    {
        var id = await BorradorConResponsableDePrivacidadAsync();
        var registro = new RegistroEnMemoria();
        using var origen = new ApiFactoryAplicar(fixture);
        using var factory = new FabricaConRegistro(origen, registro);
        using var cafeteria = factory.CrearCliente();
        using var revisor = factory.CrearCliente(TokenPruebas.GenerarTokenRevisor());
        var cuerpos = new List<string>();

        var envio = await cafeteria.EnviarARevisionAsync(id);
        var ticket = await cafeteria.GetAsync($"/api/ensambles/pos/{id}/ticket");
        var detalleCafeteria = await cafeteria.GetAsync($"/api/ensambles/pos/{id}");
        var pendientes = await revisor.GetAsync("/api/ensambles/pos/revision");
        var detalleRevision = await revisor.GetAsync($"/api/ensambles/pos/revision/{id}");
        var validacion = await revisor.ValidarAsync(id);
        foreach (var respuesta in new[] { envio, ticket, detalleCafeteria, pendientes, detalleRevision, validacion })
            cuerpos.Add(await respuesta.Content.ReadAsStringAsync());

        envio.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        pendientes.StatusCode.ShouldBe(HttpStatusCode.OK);
        detalleRevision.StatusCode.ShouldBe(HttpStatusCode.OK);
        validacion.StatusCode.ShouldBe(HttpStatusCode.OK, cuerpos[^1]);
        cuerpos.ShouldAllBe(c => !c.Contains(AplicarHttp.CodigoPrivacidad));
        registro.Entradas.ShouldNotBeEmpty();
        registro.Entradas.ShouldAllBe(e => !e.Contains(AplicarHttp.CodigoPrivacidad));
        // Los cinco movimientos tampoco lo llevan en su observación.
        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(fixture.ConnectionString, id);
        movimientos.Count.ShouldBe(5);
        movimientos.ShouldAllBe(m => !m.Observaciones.Contains(AplicarHttp.CodigoPrivacidad));
    }

    [Fact]
    public async Task Rechazar_no_deja_el_codigo_en_registros_ni_en_respuestas()
    {
        var id = await BorradorConResponsableDePrivacidadAsync();
        var registro = new RegistroEnMemoria();
        using var origen = new ApiFactoryAplicar(fixture);
        using var factory = new FabricaConRegistro(origen, registro);
        using var cafeteria = factory.CrearCliente();
        using var revisor = factory.CrearCliente(TokenPruebas.GenerarTokenRevisor());

        await cafeteria.EnviarARevisionAsync(id);
        var rechazo = await revisor.RechazarAsync(id, "Corrija las cantidades");
        var detalle = await cafeteria.GetAsync($"/api/ensambles/pos/{id}");

        rechazo.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await detalle.Content.ReadAsStringAsync()).ShouldNotContain(AplicarHttp.CodigoPrivacidad);
        registro.Entradas.ShouldAllBe(e => !e.Contains(AplicarHttp.CodigoPrivacidad));
    }

    [Fact]
    public async Task Un_intento_fallido_de_la_auto_aplicacion_tampoco_deja_el_codigo_en_los_registros()
    {
        await using (var conn = new SqlConnection(fixture.ConnectionString))
        {
            await conn.OpenAsync();
            await using var limpiar = new SqlCommand("UPDATE dbo.Pro_EnsambleCaf SET Estado = 0, FechaProximoIntento = NULL WHERE Estado = 2;", conn);
            await limpiar.ExecuteNonQueryAsync();
        }

        var vence = new DateTime(2026, 11, 24, 18, 0, 0);
        var aplica = await BorradorConResponsableDePrivacidadAsync();
        var conFaltante = await BorradorConResponsableDePrivacidadAsync();
        await ConsultasAplicar.PonerEnRevisionAsync(fixture.ConnectionString, aplica, vence.AddDays(-1), vence);
        await ConsultasAplicar.PonerEnRevisionAsync(fixture.ConnectionString, conFaltante, vence.AddDays(-1), vence);
        // Una cafetería sin Pan para el segundo: el primero lo consume todo y al segundo le faltará.
        await Siembra1052.ExistenciasEsperanzaAsync(fixture.ConnectionString, panQ050: 24.00000m);
        var registro = new RegistroEnMemoria();
        using var origen = new ApiFactoryReloj(fixture, new RelojAjustable(vence));
        using var factory = new FabricaConRegistro(origen, registro);

        var aplicados = await factory.Services.GetRequiredService<AutoAplicacionWorker>().EjecutarCicloAsync(CancellationToken.None);

        aplicados.ShouldBe(1);
        registro.Entradas.ShouldNotBeEmpty();
        registro.Entradas.ShouldAllBe(e => !e.Contains(AplicarHttp.CodigoPrivacidad));
        (await ConsultasAplicar.RevisionAsync(fixture.ConnectionString, conFaltante)).Estado.ShouldBe((byte)2);
    }
}
