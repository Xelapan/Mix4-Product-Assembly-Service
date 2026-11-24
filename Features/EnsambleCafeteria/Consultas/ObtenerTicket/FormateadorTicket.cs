using System.Globalization;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerTicket;

/// <summary>
/// Arma las líneas de texto del ticket para impresora de columnas fijas. Es lógica pura (sin base de datos) para
/// poder probar el ancho y el ajuste de palabras por separado; la impresora corta cualquier línea que exceda el ancho.
/// </summary>
public static class FormateadorTicket
{
    private const int AnchoEtiqueta = 8;
    private const int AnchoCantidad = 6;
    private const string EncabezadoPorDefecto = "MIX 4";
    private const string MarcaBorrador = "*** BORRADOR - SIN APLICAR ***";
    private const string MarcaEnRevision = "*** EN REVISION - SIN APLICAR ***";

    public static IReadOnlyList<string> Formatear(DetalleEnsamblePosDto detalle, int ancho, IReadOnlyList<string>? encabezado = null)
    {
        var lineas = new List<string>();
        var doble = new string('=', ancho);
        var simple = new string('-', ancho);
        var sinAplicar = detalle.Estado != nameof(EstadoEnsamblePos.Aplicado);
        var marca = detalle.Estado == nameof(EstadoEnsamblePos.EnRevision) ? MarcaEnRevision : MarcaBorrador;

        lineas.Add(doble);
        foreach (var titulo in encabezado is { Count: > 0 } ? encabezado : [EncabezadoPorDefecto])
            Centrar(lineas, titulo, ancho);
        Centrar(lineas, $"ENSAMBLE POS  No. {detalle.IdEnsamblePos}", ancho);
        // Un borrador o un ensamble en revisión se imprime para entregar los platos cuando hay existencia física pero aún no en el sistema;
        // la marca evita confundir ese ticket con el de un ensamble que ya movió inventario.
        if (sinAplicar) Centrar(lineas, marca, ancho);
        lineas.Add(doble);

        Campo(lineas, "Fecha", detalle.Fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture), ancho);
        Campo(lineas, "Origen", detalle.Bodega, ancho);
        Campo(lineas, "Destino", detalle.Destino, ancho);
        Campo(lineas, "Motivo", detalle.Motivo, ancho);
        Campo(lineas, "Usuario", detalle.Usuario, ancho);
        lineas.Add(simple);

        // Un borrador no tiene costo hasta aplicarse, así que no se reserva esa columna.
        const string titulos = "CANT  DESCRIPCION";
        lineas.Add(sinAplicar ? titulos[..Math.Min(titulos.Length, ancho)] : ParIzquierdaDerecha(titulos, "COSTO", ancho));
        lineas.Add(simple);
        foreach (var renglon in detalle.Renglones)
            Renglon(lineas, renglon, ancho);
        lineas.Add(simple);

        if (detalle.Costo is { } total)
        {
            lineas.Add(ParIzquierdaDerecha(string.Empty, $"TOTAL COSTO: {Costo(total)}", ancho));
            lineas.Add(simple);
        }

        var notas = lineas.Count;
        if (!string.IsNullOrWhiteSpace(detalle.Responsable)) Agregar(lineas, $"Responsable: {detalle.Responsable}", ancho, continuacion: "  ");
        if (!string.IsNullOrWhiteSpace(detalle.ObservacionTexto)) Agregar(lineas, $"Observacion: {detalle.ObservacionTexto}", ancho, continuacion: "  ");
        if (lineas.Count > notas) lineas.Add(simple);

        var movimientos = new (string Nombre, int? Id)[]
        {
            ("Egreso", detalle.IdEgreso), ("Ingreso", detalle.IdIngreso), ("Recepcion", detalle.IdRecepcion),
            ("Entrega", detalle.IdEntrega), ("Motivo", detalle.IdMovimientoMotivo)
        };
        var piezas = movimientos.Where(m => m.Id.HasValue).Select(m => $"{m.Nombre} {m.Id}").ToList();
        if (piezas.Count > 0)
        {
            AgregarPiezas(lineas, "Mov: ", piezas, ancho);
            lineas.Add(simple);
        }

        if (detalle.FechaAplicado is { } aplicado)
            Agregar(lineas, $"Aplicado: {aplicado.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}", ancho);
        lineas.Add(doble);

        return lineas;
    }

    private static string Costo(decimal valor) => valor.ToString("0.00000", CultureInfo.InvariantCulture);

    private static void Centrar(List<string> lineas, string texto, int ancho)
    {
        var partes = new List<string>();
        if (texto.Length <= ancho) partes.Add(texto);
        else Agregar(partes, texto, ancho);
        foreach (var parte in partes)
            lineas.Add(new string(' ', (ancho - parte.Length) / 2) + parte);
    }

    /// <summary>Etiquetas del encabezado con los «:» en la misma columna; un campo sin dato se omite.</summary>
    private static void Campo(List<string> lineas, string etiqueta, string? valor, int ancho)
    {
        if (string.IsNullOrWhiteSpace(valor)) return;
        Agregar(lineas, valor, ancho, continuacion: new string(' ', AnchoEtiqueta + 2), prefijo: $"{etiqueta.PadRight(AnchoEtiqueta)}: ");
    }

    /// <summary>
    /// Cantidad a la izquierda, descripción con sangría de continuación y costo pegado a la derecha en la primera línea.
    /// Si el ancho no alcanza para reservar la columna del costo, este va solo en su propia línea.
    /// </summary>
    private static void Renglon(List<string> lineas, RenglonDetalleDto renglon, int ancho)
    {
        var cantidad = renglon.Cantidad.ToString("0.00", CultureInfo.InvariantCulture);
        var prefijo = cantidad.Length < AnchoCantidad ? cantidad.PadRight(AnchoCantidad) : cantidad + " ";
        var costo = renglon.Costo is { } c ? Costo(c) : null;
        var sangria = new string(' ', prefijo.Length);

        var reservado = costo is null ? 0 : costo.Length + 1;
        var cabeCosto = costo is not null && ancho - reservado - prefijo.Length >= 8;
        var partes = new List<string>();
        Agregar(partes, renglon.Platillo, (cabeCosto ? ancho - reservado : ancho) - prefijo.Length);
        for (var i = 0; i < partes.Count; i++)
            partes[i] = (i == 0 ? prefijo : sangria) + partes[i];

        if (cabeCosto) partes[0] = ParIzquierdaDerecha(partes[0], costo!, ancho);
        lineas.AddRange(partes);
        if (costo is not null && !cabeCosto) lineas.Add(ParIzquierdaDerecha(string.Empty, costo, ancho));

        foreach (var opcion in renglon.Opciones)
            Agregar(lineas, $"{opcion.OpcionTipo}: {opcion.Articulo}", ancho, continuacion: sangria + "  ", prefijo: sangria);
    }

    /// <summary>Texto a la izquierda y valor a la derecha; si no caben juntos se recorta la izquierda.</summary>
    private static string ParIzquierdaDerecha(string izquierda, string derecha, int ancho)
    {
        var maxIzquierda = Math.Max(0, ancho - derecha.Length - 1);
        if (izquierda.Length > maxIzquierda) izquierda = izquierda[..maxIzquierda];
        var resultado = izquierda.PadRight(Math.Max(izquierda.Length, ancho - derecha.Length)) + derecha;
        return resultado.Length > ancho ? resultado[..ancho] : resultado;
    }

    /// <summary>Junta piezas completas (p. ej. «Egreso 123») en cada línea para no separar el nombre de su número.</summary>
    private static void AgregarPiezas(List<string> lineas, string inicio, IReadOnlyList<string> piezas, int ancho)
    {
        var sangria = new string(' ', inicio.Length);
        var actual = inicio;
        var vacia = true;
        foreach (var pieza in piezas)
        {
            var separador = vacia ? string.Empty : "  ";
            if (actual.Length + separador.Length + pieza.Length > ancho && !vacia)
            {
                lineas.Add(actual);
                actual = sangria;
                separador = string.Empty;
            }

            if (actual.Length + pieza.Length > ancho)
            {
                var cabe = Math.Max(1, ancho - actual.Length);
                lineas.Add(actual + pieza[..Math.Min(cabe, pieza.Length)]);
                actual = sangria;
                vacia = true;
                continue;
            }

            actual += separador + pieza;
            vacia = false;
        }

        if (!vacia || actual.Trim().Length > 0) lineas.Add(actual);
    }

    /// <summary>
    /// Agrega el texto partido por palabras; una palabra que no cabe sola se corta. El <paramref name="prefijo"/> (etiqueta o sangría) va en
    /// la primera línea y las siguientes llevan <paramref name="continuacion"/>.
    /// </summary>
    private static void Agregar(List<string> lineas, string texto, int ancho, string continuacion = "", string prefijo = "")
    {
        var actual = prefijo;
        var hayPalabra = false;

        foreach (var palabra in texto.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var resto = palabra;
            while (true)
            {
                var separador = hayPalabra ? " " : string.Empty;
                if (actual.Length + separador.Length + resto.Length <= ancho)
                {
                    actual += separador + resto;
                    hayPalabra = true;
                    break;
                }

                if (hayPalabra)
                {
                    lineas.Add(actual);
                    actual = continuacion;
                    hayPalabra = false;
                    continue;
                }

                var cabe = Math.Max(1, ancho - actual.Length);
                if (resto.Length <= cabe)
                {
                    actual += resto;
                    hayPalabra = true;
                    break;
                }

                lineas.Add(actual + resto[..cabe]);
                resto = resto[cabe..];
                actual = continuacion;
            }
        }

        if (hayPalabra || lineas.Count == 0) lineas.Add(actual);
    }
}
