using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class AsignarResponsableTests
{
    private static readonly DateTime Fecha = new(2026, 11, 19, 9, 0, 0);
    private const string Usuario = "87101adf-e0c5-485c-be10-6255c1baac75";

    private static EnsamblePos Borrador() => EnsamblePos.Crear(59, Usuario, Fecha);

    [Fact]
    public void Asigna_el_responsable_en_un_borrador()
    {
        var doc = Borrador();

        doc.AsignarResponsable(98001);

        doc.IdResponsable.ShouldBe(98001);
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Cambia_el_responsable_ya_asignado()
    {
        var doc = Borrador();
        doc.AsignarResponsable(98001);

        doc.AsignarResponsable(98004);

        doc.IdResponsable.ShouldBe(98004);
    }

    [Fact]
    public void Con_null_quita_el_responsable()
    {
        var doc = Borrador();
        doc.AsignarResponsable(98001);

        doc.AsignarResponsable(null);

        doc.IdResponsable.ShouldBeNull();
    }

    [Fact]
    public void Un_ensamble_eliminado_no_cambia_de_responsable()
    {
        var doc = Borrador();
        doc.Eliminar(Fecha, null);

        Should.Throw<ReglaNegocioException>(() => doc.AsignarResponsable(98001));
    }
}
