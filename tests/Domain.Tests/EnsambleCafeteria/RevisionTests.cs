using Domain.Tests.Datos;
using Domain.Tests.EnsambleCafeteria.Datos;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;
using static Domain.Tests.Datos.Fabrica;

namespace Domain.Tests.EnsambleCafeteria;

/// <summary>
/// Flujo de Completado (sin existencias) y auditoría posterior (Aceptado / Rechazado con motivo seleccionable).
/// </summary>
public class RevisionTests
{
    private static readonly DateTime Lunes9 = new(2026, 11, 23, 9, 0, 0);
    private static readonly DateTime Lunes10 = new(2026, 11, 23, 10, 0, 0);
    private static readonly DateTime Lunes11 = new(2026, 11, 23, 11, 0, 0);
    private const string Cajero = "87101adf-e0c5-485c-be10-6255c1baac75";
    private const string Aplicador = "33d87bdd-b966-4883-92c5-f8b1348edb99";
    private const string Revisor = "22d87bdd-b966-4883-92c5-f8b1348edb10";
    private const int Esperanza = 59, Gth = 70373, Responsable = 98001;

    private static ResultadoCalculo CalculoAplicable() =>
        CalculadoraEnsamble.Calcular(Esperanza, EnsamblePos1052.Entrada(EnsamblePos1052.ExistenciasEsperanza));

    private static ResultadoCalculo CalculoConFaltantes() =>
        CalculadoraEnsamble.Calcular(ParqueCentral.Id, EnsamblePos1052.Entrada(ParqueCentral.Existencias));

    private static ResultadoCalculo CalculoDescuadrado() =>
        CalculadoraEnsamble.Calcular(1, new EntradaCalculo(
            [Item(80030, 1), Item(80032, 1)],
            new Dictionary<int, FormulacionArticulo>
            {
                [80030] = Formula(Insumo(80031, "insumo", 1.00000m, 1.00000m)),
                [80032] = Formula(Insumo(80031, "insumo", 1.00000m, 2.00000m)),
            },
            new Dictionary<int, ArticuloCatalogo>
            {
                [80030] = Articulo(80030, "Plato"),
                [80032] = Articulo(80032, "Plato B"),
            },
            Existencias((80031, 5.00000m))));

    private static EnsamblePos Borrador(bool renglon = true, int? destino = Gth, bool motivo = true)
    {
        var doc = EnsamblePos.Crear(Esperanza, Cajero, Lunes9);
        doc.CambiarEncabezado(motivo ? Motivo.De(43) : null, "Refacción", destino.HasValue ? new BodegaDestino(destino.Value) : null);
        if (renglon)
            doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha);
        return doc;
    }

    private static readonly MovimientosAplicados Movimientos = new(1, 2, 3, 4, 5, 6);

    private static EnsamblePos AplicadoPendiente()
    {
        var doc = Borrador();
        doc.Aplicar(CalculoAplicable(), Movimientos, Lunes10, Responsable, Aplicador, idUsuarioMix4Aplico: 12);
        return doc;
    }

    #region Completar

    [Fact]
    public void Completar_con_faltantes_pasa_a_Completado_y_bloquea_edicion_y_eliminacion()
    {
        var doc = Borrador();

        doc.Completar(CalculoConFaltantes(), Responsable, Cajero, 7, Lunes10);

        doc.Estado.ShouldBe(EstadoEnsamblePos.Completado);
        doc.IdResponsable.ShouldBe(Responsable);
        doc.IdUsuarioCompletado.ShouldBe(Cajero);
        doc.IdUsuarioMix4Completado.ShouldBe(7);
        doc.FechaCompletado.ShouldBe(Lunes10);

        Should.Throw<ReglaNegocioException>(() =>
            doc.CambiarEncabezado(Motivo.De(43), "Otro", new BodegaDestino(Gth)));
        Should.Throw<ReglaNegocioException>(() =>
            doc.AgregarRenglon(EnsamblePos1052.Pollo, new Cantidad(1), [], Configuraciones.PolloALaPlancha));
        Should.Throw<ReglaNegocioException>(() => doc.Eliminar(Lunes11, 7));
    }

    [Fact]
    public void Completar_sin_responsable_se_rechaza()
    {
        var doc = Borrador();

        Should.Throw<ReglaNegocioException>(() => doc.Completar(CalculoConFaltantes(), null, Cajero, 7, Lunes10));
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Completar_sin_faltantes_se_rechaza()
    {
        var doc = Borrador();

        var ex = Should.Throw<ReglaNegocioException>(() => doc.Completar(CalculoAplicable(), Responsable, Cajero, 7, Lunes10));

        ex.Message.ShouldContain("existencias suficientes");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Completar_con_descuadre_se_rechaza()
    {
        var doc = Borrador();

        var ex = Should.Throw<ReglaNegocioException>(() => doc.Completar(CalculoDescuadrado(), Responsable, Cajero, 7, Lunes10));

        ex.Message.ShouldContain("no cuadra");
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public void Completado_puede_aplicarse_cuando_hay_existencias()
    {
        var doc = Borrador();
        doc.Completar(CalculoConFaltantes(), Responsable, Cajero, 7, Lunes10);

        doc.Aplicar(CalculoAplicable(), Movimientos, Lunes11, Responsable, Aplicador, 12);

        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
        doc.IdResponsable.ShouldBe(Responsable);
        doc.IdUsuarioAplico.ShouldBe(Aplicador);
        doc.FechaAplicado.ShouldBe(Lunes11);
    }

    #endregion
}
