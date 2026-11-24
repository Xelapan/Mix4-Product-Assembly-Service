using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerTicket;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>Formato del ticket de 40 columnas: lógica pura, sin base de datos.</summary>
public class FormateadorTicketTests
{
    private static DetalleEnsamblePosDto Detalle(
        string platillo = "Pollo a la Plancha", string? responsable = "Responsable Alta", string? destino = "GTH") =>
        new()
        {
            IdEnsamblePos = 1052,
            Bodega = "111CAF",
            Fecha = new DateTime(2026, 10, 26, 12, 40, 0),
            Destino = destino,
            Motivo = "Consumo Personal",
            Estado = "Aplicado",
            Usuario = "cajero.esperanza",
            Costo = 90.27024m,
            ObservacionTexto = "Entrega para turno de la tarde",
            FechaAplicado = new DateTime(2026, 10, 26, 12, 41, 0),
            Responsable = responsable,
            IdResponsable = 98001,
            IdEgreso = 20000201,
            IdIngreso = 20000202,
            IdRecepcion = 20000203,
            IdEntrega = 20000204,
            IdMovimientoMotivo = 20000205,
            Renglones =
            [
                new RenglonDetalleDto
                {
                    IdRenglon = 1, Cantidad = 4m, Costo = 36.78192m, Platillo = platillo,
                    Opciones =
                    [
                        new OpcionDetalleDto { OpcionTipo = "Guarnicion 1", Articulo = "Porcion ensalada mixta" },
                        new OpcionDetalleDto { OpcionTipo = "Bebida", Articulo = "Limonada cardamomo" }
                    ]
                }
            ]
        };

    [Fact]
    public void Ninguna_linea_supera_el_ancho_aun_con_textos_largos()
    {
        var detalle = Detalle(platillo: "Chuleta de cerdo en salsa de champinones con hierbas finas y papas al horno");

        var lineas = FormateadorTicket.Formatear(detalle, 40);

        lineas.ShouldAllBe(l => l.Length <= 40);
    }

    [Fact]
    public void Una_palabra_mas_larga_que_el_ancho_se_corta()
    {
        var lineas = FormateadorTicket.Formatear(Detalle(platillo: new string('X', 100)), 40, ["TITULO"]);

        lineas.ShouldAllBe(l => l.Length <= 40);
        lineas.Sum(l => l.Count(c => c == 'X')).ShouldBe(100);
    }

    [Fact]
    public void El_ajuste_parte_por_palabras_sin_perderlas()
    {
        var detalle = Detalle(platillo: "Chuleta de cerdo en salsa de champinones con hierbas finas");

        var lineas = FormateadorTicket.Formatear(detalle, 40);

        var texto = string.Join(' ', lineas.Select(l => l.Trim()));
        texto.ShouldContain("Chuleta de cerdo en salsa de champinones con hierbas finas".Split(' ')[^1]);
        lineas.Where(l => l.Contains("champinones") || l.Contains("hierbas")).ShouldNotBeEmpty();
        lineas.ShouldNotContain(l => l.Contains("champino ") || l.EndsWith("cham"));
    }

    [Fact]
    public void Cada_renglon_lleva_cantidad_y_platillo_y_debajo_sus_guarniciones()
    {
        var lineas = FormateadorTicket.Formatear(Detalle(), 40);

        var i = lineas.ToList().FindIndex(l => l.Contains("Pollo a la Plancha"));
        i.ShouldBeGreaterThanOrEqualTo(0);
        lineas[i].ShouldStartWith("4.00  Pollo");
        lineas[i + 1].ShouldBe("      Guarnicion 1: Porcion ensalada");
        lineas[i + 2].ShouldBe("        mixta");
        lineas[i + 3].ShouldBe("      Bebida: Limonada cardamomo");
    }

    [Fact]
    public void El_renglon_muestra_su_costo_y_sin_costo_no_lo_muestra()
    {
        var con = FormateadorTicket.Formatear(Detalle(), 40);
        var sin = FormateadorTicket.Formatear(Detalle() with
        {
            Renglones = [Detalle().Renglones[0] with { Costo = null }]
        }, 40);

        con.ShouldContain(l => l.StartsWith("4.00") && l.EndsWith("36.78192") && l.Length == 40);
        sin.ShouldNotContain(l => l.Contains("36.78192"));
        sin.Single(l => l.StartsWith("4.00")).ShouldBe("4.00  Pollo a la Plancha");
    }

    [Fact]
    public void Trae_encabezado_responsable_y_movimientos()
    {
        var texto = string.Join('\n', FormateadorTicket.Formatear(Detalle(), 40));

        texto.ShouldContain("1052");
        texto.ShouldContain("26/10/2026 12:40");
        texto.ShouldContain("111CAF");
        texto.ShouldContain("GTH");
        texto.ShouldContain("Consumo Personal");
        texto.ShouldContain("Responsable Alta");
        foreach (var id in new[] { "20000201", "20000202", "20000203", "20000204", "20000205" })
            texto.ShouldContain(id);
    }

    [Fact]
    public void Sin_destino_ni_responsable_no_inventa_lineas_vacias_de_valor()
    {
        var texto = string.Join('\n', FormateadorTicket.Formatear(Detalle(responsable: null, destino: null), 40));

        texto.ShouldNotContain("Responsable");
        texto.ShouldNotContain("Destino");
    }

    [Fact]
    public void Nunca_incluye_el_codigo_de_empleado()
    {
        var detalle = Detalle(responsable: "Responsable Alta");

        var texto = string.Join('\n', FormateadorTicket.Formatear(detalle, 40));

        texto.ShouldNotContain("7499");
    }

    [Fact]
    public void Respeta_un_ancho_distinto()
    {
        var lineas = FormateadorTicket.Formatear(Detalle(), 24);

        lineas.ShouldAllBe(l => l.Length <= 24);
    }

    [Fact]
    public void Formato_completo_a_40_columnas()
    {
        var lineas = FormateadorTicket.Formatear(Detalle(), 40);

        string.Join('\n', lineas).ShouldBe(string.Join('\n',
        [
            "========================================",
            "                 MIX 4",
            "         ENSAMBLE POS  No. 1052",
            "========================================",
            "Fecha   : 26/10/2026 12:40",
            "Origen  : 111CAF",
            "Destino : GTH",
            "Motivo  : Consumo Personal",
            "Usuario : cajero.esperanza",
            "----------------------------------------",
            "CANT  DESCRIPCION                  COSTO",
            "----------------------------------------",
            "4.00  Pollo a la Plancha        36.78192",
            "      Guarnicion 1: Porcion ensalada",
            "        mixta",
            "      Bebida: Limonada cardamomo",
            "----------------------------------------",
            "                   TOTAL COSTO: 90.27024",
            "----------------------------------------",
            "Responsable: Responsable Alta",
            "Observacion: Entrega para turno de la",
            "  tarde",
            "----------------------------------------",
            "Mov: Egreso 20000201  Ingreso 20000202",
            "     Recepcion 20000203",
            "     Entrega 20000204  Motivo 20000205",
            "----------------------------------------",
            "Aplicado: 26/10/2026 12:41",
            "========================================"
        ]));
    }

    [Fact]
    public void Usa_las_lineas_de_encabezado_recibidas_centradas()
    {
        var lineas = FormateadorTicket.Formatear(Detalle(), 40, ["CAFETERIA", "SUCURSAL CENTRO"]);

        lineas[1].ShouldBe(new string(' ', 15) + "CAFETERIA");
        lineas[2].ShouldBe(new string(' ', 12) + "SUCURSAL CENTRO");
    }

    [Fact]
    public void Sin_costo_de_encabezado_no_hay_total()
    {
        var lineas = FormateadorTicket.Formatear(Detalle() with { Costo = null }, 40);

        lineas.ShouldNotContain(l => l.Contains("TOTAL COSTO"));
    }

    [Fact]
    public void Sin_observacion_no_hay_linea_de_observacion()
    {
        var lineas = FormateadorTicket.Formatear(Detalle() with { ObservacionTexto = "" }, 40);

        lineas.ShouldNotContain(l => l.Contains("Observacion"));
    }

    [Fact]
    public void Un_nombre_largo_en_ancho_minimo_respeta_el_ancho()
    {
        var lineas = FormateadorTicket.Formatear(Detalle(platillo: "Chuleta de cerdo en salsa de champinones"), 16);

        lineas.ShouldAllBe(l => l.Length <= 16);
    }

    // Un borrador aún no tiene costo, movimientos ni fecha de aplicado.
    private static DetalleEnsamblePosDto Borrador() => Detalle(responsable: null) with
    {
        Estado = "Borrador",
        Costo = null,
        FechaAplicado = null,
        IdResponsable = null,
        IdEgreso = null,
        IdIngreso = null,
        IdRecepcion = null,
        IdEntrega = null,
        IdMovimientoMotivo = null,
        Renglones = [Detalle().Renglones[0] with { Costo = null }]
    };

    [Fact]
    public void Un_borrador_lleva_la_marca_de_borrador_sin_aplicar()
    {
        var lineas = FormateadorTicket.Formatear(Borrador(), 40);

        lineas.ShouldContain(l => l.Trim() == "*** BORRADOR - SIN APLICAR ***");
        var todo = string.Join('\n', lineas);
        todo.ShouldContain("ENSAMBLE POS  No. 1052");
        todo.ShouldContain("Pollo a la Plancha");
        todo.ShouldContain("Guarnicion 1: Porcion ensalada");
        todo.ShouldNotContain("Mov:");
        todo.ShouldNotContain("Aplicado:");
    }

    [Fact]
    public void Un_ensamble_en_revision_lleva_la_marca_de_en_revision_y_no_la_de_borrador()
    {
        var lineas = FormateadorTicket.Formatear(Borrador() with { Estado = "EnRevision" }, 40);

        lineas.ShouldContain(l => l.Trim() == "*** EN REVISION - SIN APLICAR ***");
        lineas.ShouldNotContain(l => l.Contains("BORRADOR"));
        lineas.ShouldAllBe(l => l.Length <= 40);
    }

    [Fact]
    public void Un_borrador_no_muestra_la_columna_de_costo_ni_el_total()
    {
        var lineas = FormateadorTicket.Formatear(Borrador(), 40);

        lineas.ShouldContain(l => l.TrimEnd() == "CANT  DESCRIPCION");
        lineas.ShouldNotContain(l => l.Contains("COSTO"));
    }

    [Theory]
    [InlineData(40)]
    [InlineData(16)]
    public void Un_borrador_respeta_el_ancho(int ancho)
    {
        FormateadorTicket.Formatear(Borrador(), ancho).ShouldAllBe(l => l.Length <= ancho);
    }

    [Fact]
    public void Un_ensamble_aplicado_no_lleva_la_marca_de_borrador()
    {
        FormateadorTicket.Formatear(Detalle(), 40).ShouldNotContain(l => l.Contains("BORRADOR"));
    }
}
