using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Features.Tests.Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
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

    [Fact]
    public async Task Flujo_aplicar_y_consultar_historial_no_deja_el_codigo_en_registros_ni_en_respuestas()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(fixture.ConnectionString);
        var id1 = await Siembra1052.EnsamblePos1052Async(fixture.ConnectionString, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var id2 = await Siembra1052.EnsamblePos1052Async(fixture.ConnectionString, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var registro = new RegistroEnMemoria();
        using var origen = new ApiFactoryAplicar(fixture);
        using var factory = new FabricaConRegistro(origen, registro);
        using var cafeteria = factory.CrearCliente();
        using var revisor = factory.CrearCliente(TokenPruebas.GenerarTokenRevisor());

        var aplicar1 = await cafeteria.AplicarAsync(id1, AplicarHttp.CodigoPrivacidad);
        var aplicar2 = await cafeteria.AplicarAsync(id2, AplicarHttp.CodigoPrivacidad);
        var ticket = await cafeteria.GetAsync($"/api/ensambles/pos/{id1}/ticket");
        var detalleCafeteria = await cafeteria.GetAsync($"/api/ensambles/pos/{id1}");
        var hoy = DateTime.Today.ToString("yyyy-MM-dd");
        var historial = await revisor.GetAsync($"/api/ensambles/pos/revision/historial?fechaInicio={hoy}&fechaFin={hoy}");
        var detalleHistorial = await revisor.GetAsync($"/api/ensambles/pos/revision/historial/{id1}");

        var cuerpos = new List<string>();
        foreach (var r in new[] { aplicar1, aplicar2, ticket, detalleCafeteria, historial, detalleHistorial })
            cuerpos.Add(await r.Content.ReadAsStringAsync());

        aplicar1.StatusCode.ShouldBe(HttpStatusCode.OK);
        aplicar2.StatusCode.ShouldBe(HttpStatusCode.OK);
        historial.StatusCode.ShouldBe(HttpStatusCode.OK);
        detalleHistorial.StatusCode.ShouldBe(HttpStatusCode.OK);

        cuerpos.ShouldAllBe(c => !c.Contains(AplicarHttp.CodigoPrivacidad));
        registro.Entradas.ShouldNotBeEmpty();
        registro.Entradas.ShouldAllBe(e => !e.Contains(AplicarHttp.CodigoPrivacidad));

        var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(fixture.ConnectionString, id1);
        movimientos.Count.ShouldBe(5);
        movimientos.ShouldAllBe(m => !m.Observaciones.Contains(AplicarHttp.CodigoPrivacidad));
    }
}
