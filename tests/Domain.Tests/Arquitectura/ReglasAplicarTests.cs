using System.Text.RegularExpressions;
using Shouldly;

namespace Domain.Tests.Arquitectura;

/// <summary>
/// Revisión por búsqueda en el código fuente: sin tablas de pedidos, la única SQL
/// string nueva es la lectura con bloqueo y ningún <c>Math.Round</c> fuera de <c>Redondeo</c>. No necesita base de datos.
/// </summary>
public class ReglasAplicarTests
{
    private static readonly string[] CarpetasProduccion = ["Common", "Domain", "Features", "Infrastructure"];

    /// <summary>Archivos nuevos en producción (relativos a la raíz del repositorio).</summary>
    private static readonly string[] ArchivosDe004 =
    [
        "Domain/Comun/FaltanteExistenciasException.cs",
        "Domain/Calculo/Aplicacion/MovimientosAplicados.cs",
        "Domain/Calculo/Aplicacion/PlanAplicacion.cs",
        "Domain/Puertos/IMovimientosInventario.cs",
        "Infrastructure/Persistence/ExistenciasConBloqueo.cs",
        "Infrastructure/Persistence/MovimientosInventario.cs",
        "Infrastructure/Persistence/Modelos/Movimiento.cs",
        "Infrastructure/Persistence/Modelos/MovimientoDetalle.cs",
        "Infrastructure/Persistence/Modelos/Ensamble.cs",
        "Infrastructure/Persistence/Modelos/BitacoraExistenciaNegativa.cs",
        "Infrastructure/Persistence/Configuraciones/MovimientoConfiguration.cs",
        "Infrastructure/Persistence/Configuraciones/MovimientoDetalleConfiguration.cs",
        "Infrastructure/Persistence/Configuraciones/EnsambleConfiguration.cs",
        "Infrastructure/Persistence/Configuraciones/BitacoraExistenciaNegativaConfiguration.cs",
        "Features/EnsambleCafeteria/Comun/AplicadorEnsamble.cs",
        "Features/EnsambleCafeteria/ValidarEnsamblePos/ValidarEnsamblePosCommand.cs",
        "Features/EnsambleCafeteria/ValidarEnsamblePos/ValidarEnsamblePosDto.cs",
        "Features/EnsambleCafeteria/ValidarEnsamblePos/ValidarEnsamblePosEndpoint.cs",
        "Features/EnsambleCafeteria/ValidarEnsamblePos/ValidarEnsamblePosHandler.cs",
        "Features/EnsambleCafeteria/ValidarEnsamblePos/ValidarEnsamblePosValidator.cs",
    ];

    private static readonly Regex SqlEnString = new(@"\b(FromSql|FromSqlRaw|ExecuteSql|ExecuteSqlRaw|SqlQuery|SqlQueryRaw)\b");

    private static string RaizRepositorio()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "mix4-product-assembly-service.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No se encontró la raíz del repositorio.");
    }

    /// <summary>Todos los .cs de producción (sin bin, obj ni migraciones), como (ruta relativa con «/», contenido).</summary>
    private static List<(string Ruta, string Texto)> CodigoDeProduccion()
    {
        var raiz = RaizRepositorio();
        return CarpetasProduccion
            .SelectMany(c => Directory.EnumerateFiles(Path.Combine(raiz, c), "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}Migraciones{Path.DirectorySeparatorChar}"))
            .Select(f => (Path.GetRelativePath(raiz, f).Replace('\\', '/'), File.ReadAllText(f)))
            .ToList();
    }

    [Fact]
    public void Los_archivos_de_la_004_existen()
    {
        var raiz = RaizRepositorio();
        foreach (var archivo in ArchivosDe004)
            File.Exists(Path.Combine(raiz, archivo)).ShouldBeTrue(archivo);
    }

    [Fact]
    public void Ninguna_tabla_de_pedidos_esta_mapeada_ni_escrita()
    {
        var conPedidos = CodigoDeProduccion()
            .Where(c => Regex.IsMatch(c.Texto, @"Pro_Pedido|Inv_Pedido|PedidoMovInventario", RegexOptions.IgnoreCase)
                     || Regex.IsMatch(c.Texto, @"\bPedido[A-Za-z]*\b"))
            .Select(c => c.Ruta)
            .ToList();

        conPedidos.ShouldBeEmpty();
    }

    [Fact]
    public void La_unica_sql_en_string_de_la_004_es_la_lectura_con_bloqueo()
    {
        var raiz = RaizRepositorio();
        foreach (var archivo in ArchivosDe004.Where(a => !a.EndsWith("ExistenciasConBloqueo.cs")))
            SqlEnString.IsMatch(File.ReadAllText(Path.Combine(raiz, archivo))).ShouldBeFalse(archivo);

        var conBloqueo = CodigoDeProduccion().Where(c => Regex.IsMatch(c.Texto, @"WITH\s*\(\s*UPDLOCK")).Select(c => c.Ruta).ToList();
        conBloqueo.ShouldBe(["Infrastructure/Persistence/ExistenciasConBloqueo.cs"]);
    }

    [Fact]
    public void Ni_Dapper_ni_SqlConnection_en_produccion()
    {
        CodigoDeProduccion()
            .Where(c => Regex.IsMatch(c.Texto, @"\bDapper\b|\bSqlConnection\b"))
            .Select(c => c.Ruta)
            .ShouldBeEmpty();
    }

    [Fact]
    public void Ningun_Math_Round_fuera_de_Redondeo()
    {
        CodigoDeProduccion()
            .Where(c => c.Texto.Contains("Math.Round") && c.Ruta != "Domain/Comun/Redondeo.cs")
            .Select(c => c.Ruta)
            .ShouldBeEmpty();
    }
}
