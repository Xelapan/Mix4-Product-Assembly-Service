using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Domain.Tests.Arquitectura;

/// <summary>
/// Regla de arquitectura: ningún archivo en Features/ debe contener IgnoreQueryFilters.
/// El filtro global de EF debe respetarse en todos los slices de Features.
/// </summary>
public class ReglasEliminarTests
{
    private const string CarpetaFeatures = "Features";

    private static string RaizRepositorio()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "mix4-product-assembly-service.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No se encontró la raíz del repositorio.");
    }

    private static List<(string Ruta, string Texto)> ArchivosDeFeatures()
    {
        var raiz = RaizRepositorio();
        return Directory.EnumerateFiles(Path.Combine(raiz, CarpetaFeatures), "*.cs", SearchOption.AllDirectories)
            .Select(f => (Path.GetRelativePath(raiz, f).Replace('\\', '/'), File.ReadAllText(f)))
            .ToList();
    }

    [Fact]
    public void Ningun_archivo_de_Features_contiene_IgnoreQueryFilters()
    {
        var archivosConIgnore = ArchivosDeFeatures()
            .Where(a => Regex.IsMatch(a.Texto, @"\bIgnoreQueryFilters\b"))
            .Select(a => a.Ruta)
            .ToList();

        archivosConIgnore.ShouldBeEmpty("Ningún archivo de Features/ debe usar IgnoreQueryFilters.");
    }
}
