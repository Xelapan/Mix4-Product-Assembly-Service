using mix4_product_assembly_service.Common.Presentacion;
using Shouldly;
using Xunit;

namespace Features.Tests.Comun;

public class CodigoEntidadTests
{
    [Theory]
    [InlineData("111CAF", "Cafeteria Esperanza", "111CAF")]
    [InlineData("  gth  ", "Guatemala", "GTH")]
    [InlineData("Caf-ñ1", "Nombre", "CAF-Ñ1")]
    public void Mostrar_con_codigo_devuelve_el_codigo_recortado_y_en_mayuscula(string codigo, string nombre, string esperado) =>
        CodigoEntidad.Mostrar(codigo, nombre).ShouldBe(esperado);

    [Theory]
    [InlineData(null, " cafeteria norte ", "CAFETERIA NORTE")]
    [InlineData("", "Tienda uno", "TIENDA UNO")]
    [InlineData("   ", "Tienda dos", "TIENDA DOS")]
    public void Mostrar_sin_codigo_devuelve_el_nombre_en_mayuscula(string? codigo, string nombre, string esperado) =>
        CodigoEntidad.Mostrar(codigo, nombre).ShouldBe(esperado);

    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", "")]
    public void Mostrar_sin_codigo_ni_nombre_devuelve_null(string? codigo, string? nombre) =>
        CodigoEntidad.Mostrar(codigo, nombre).ShouldBeNull();
}
