using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.EnsamblePos;

namespace Domain.Tests.Datos;

internal static class Usuarios
{
    /// <summary>Usuario distinto del creador de los ensambles de prueba (<c>87101adf-…</c>).</summary>
    public const string Revisor = "22d87bdd-b966-4883-92c5-f8b1348edb10";
}

internal static class EnsamblePosPruebas
{
    /// <summary>
    /// Recorre el flujo completo hasta Aplicado: el creador envía el borrador a revisión y un revisor distinto lo valida.
    /// </summary>
    public static void EnviarYAplicar(
        this EnsamblePos doc, ResultadoCalculo calculo, MovimientosAplicados movimientos, DateTime fecha, int idResponsable)
    {
        doc.AsignarResponsable(idResponsable);
        doc.EnviarARevision(calculo, doc.IdUsuario, null, fecha, new TimeOnly(18, 0));
        doc.Aplicar(calculo, movimientos, fecha, idResponsable, Usuarios.Revisor);
    }
}
