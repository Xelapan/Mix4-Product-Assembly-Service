using System.Text.RegularExpressions;
using Shouldly;

namespace Domain.Tests.Arquitectura;

/// <summary>
/// Revisión por búsqueda en el código fuente: las consultas
/// <c>Features/EnsambleCafeteria/Consultas/</c> son de solo lectura, sin SQL en texto, sin cargar ni crear el agregado y
/// sin redondeos propios. No necesita base de datos.
/// </summary>
public class ReglasConsultasTests
{
    private const string CarpetaConsultas = "Features/EnsambleCafeteria/Consultas";

    private static readonly string[] Slices = ["ListarEnsamblesPos", "ObtenerDetalle", "ObtenerMateriasPrimasDescargadas"];

    private static string RaizRepositorio()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "mix4-product-assembly-service.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No se encontró la raíz del repositorio.");
    }

    /// <summary>Todos los .cs de la carpeta de consultas, como (ruta relativa con «/», contenido).</summary>
    private static List<(string Ruta, string Texto)> ArchivosDeConsultas()
    {
        var raiz = RaizRepositorio();
        return Directory.EnumerateFiles(Path.Combine(raiz, CarpetaConsultas), "*.cs", SearchOption.AllDirectories)
            .Select(f => (Path.GetRelativePath(raiz, f).Replace('\\', '/'), File.ReadAllText(f)))
            .ToList();
    }

    private static List<string> ArchivosQueCoinciden(string patron) =>
        ArchivosDeConsultas().Where(a => Regex.IsMatch(a.Texto, patron)).Select(a => a.Ruta).ToList();

    [Fact]
    public void Las_tres_consultas_existen_con_sus_archivos()
    {
        var raiz = RaizRepositorio();
        foreach (var slice in Slices)
        {
            foreach (var sufijo in new[] { "Query", "Handler", "Endpoint", "Validator", "Profile" })
            {
                var nombre = slice == "ObtenerMateriasPrimasDescargadas" && sufijo == "Profile"
                    ? "MateriasPrimasDescargadasProfile.cs"
                    : $"{slice}{sufijo}.cs";
                File.Exists(Path.Combine(raiz, CarpetaConsultas, slice, nombre)).ShouldBeTrue($"{slice}/{nombre}");
            }
        }
    }

    [Fact]
    public void Ninguna_consulta_guarda_cambios()
    {
        ArchivosQueCoinciden(@"\bSaveChanges(Async)?\b").ShouldBeEmpty();
    }

    [Fact]
    public void Ninguna_consulta_usa_SQL_en_texto()
    {
        ArchivosQueCoinciden(@"\b(FromSql|FromSqlRaw|FromSqlInterpolated|SqlQuery|SqlQueryRaw|ExecuteSql|ExecuteSqlRaw|ExecuteSqlInterpolated)\b")
            .ShouldBeEmpty();
    }

    [Fact]
    public void Ninguna_consulta_carga_ni_crea_el_agregado()
    {
        ArchivosQueCoinciden(@"\bCargarEnsamblePosAsync\b").ShouldBeEmpty();
        ArchivosQueCoinciden(@"\bEnsamblePos\.Crear\b|\bnew\s+EnsamblePos\b").ShouldBeEmpty();
    }

    [Fact]
    public void Ninguna_consulta_usa_Math_Round()
    {
        ArchivosQueCoinciden(@"\bMath\.Round\b").ShouldBeEmpty();
    }
}
