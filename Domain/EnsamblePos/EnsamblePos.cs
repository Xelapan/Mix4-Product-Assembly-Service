using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Calculo.Aplicacion;

namespace mix4_product_assembly_service.Domain.EnsamblePos;

public class EnsamblePos
{
    private readonly List<Renglon> _renglones = [];

    public int IdEnsamblePos { get; internal set; }
    public int IdBodega { get; private set; }
    public BodegaDestino? Destino { get; private set; }
    public DateTime Fecha { get; private set; }
    public string IdUsuario { get; private set; } = string.Empty;

    /// <summary>Id de usuario de Mix4 del token al crear (claim <c>nameidentifier</c>); <c>null</c> si el token no lo trae.</summary>
    public int? IdUsuarioMix4 { get; private set; }
    public EstadoEnsamblePos Estado { get; private set; }
    public Motivo? Motivo { get; private set; }
    public Observacion Observacion { get; private set; } = Observacion.Vacia;

    public int? IdEgreso { get; internal set; }
    public int? IdIngreso { get; internal set; }
    public int? IdEnsamble { get; internal set; }
    public int? IdRecepcion { get; internal set; }
    public int? IdEntrega { get; internal set; }

    /// <summary>Movimiento del motivo en el destino; <c>null</c> en borradores y en los aplicados antes de existir.</summary>
    public int? IdMovimientoMotivo { get; internal set; }

    /// <summary>Traslado automático desde la panadería hermana cuando faltaron materias primas elegibles.</summary>
    public int? IdTrasladoEgreso { get; internal set; }
    public int? IdTrasladoIngreso { get; internal set; }

    /// <summary>Empleado (<c>IdEntidad</c>) que responde por el ensamble; <c>null</c> mientras no se asigne.</summary>
    public int? IdResponsable { get; internal set; }
    public DateTime? FechaAplicado { get; internal set; }

    /// <summary>Quien envió el ensamble a revisión (legado).</summary>
    public string? IdUsuarioEnvio { get; private set; }
    public int? IdUsuarioMix4Envio { get; private set; }
    public DateTime? FechaEnvio { get; private set; }

    /// <summary>Quien aplicó el ensamble (GUID de Mix3 y Mix4).</summary>
    public string? IdUsuarioAplico { get; private set; }
    public int? IdUsuarioMix4Aplico { get; private set; }

    /// <summary>Quien completó el ensamble por falta de existencias y cuándo.</summary>
    public string? IdUsuarioCompletado { get; private set; }
    public int? IdUsuarioMix4Completado { get; private set; }
    public DateTime? FechaCompletado { get; private set; }

    /// <summary>Estado de la auditoría posterior a la aplicación (Pendiente, Aceptado o Rechazado).</summary>
    public EstadoRevision EstadoRevision { get; private set; } = EstadoRevision.Pendiente;

    /// <summary>Categoría seleccionada cuando el revisor marca una observación/rechazo.</summary>
    public TipoMotivoRevision? TipoMotivoRevision { get; private set; }

    /// <summary>Quien lo revisó (aceptó o marcó con observación) y cuándo.</summary>
    public string? IdUsuarioRevision { get; private set; }
    public int? IdUsuarioMix4Revision { get; private set; }
    public DateTime? FechaRevision { get; private set; }

    /// <summary>Detalle opcional de la observación/rechazo del revisor.</summary>
    public string? MotivoRechazo { get; private set; }
    public bool AplicadoAutomatico { get; private set; }

    /// <summary>Legado de auto-aplicación; ya no se usa.</summary>
    public DateTime? FechaProximoIntento { get; private set; }

    public const int MaximoMotivoRechazo = 500;

    public DateTime? Debaja { get; private set; }
    public int? IdUsuarioBajaMix4 { get; private set; }
    public bool EsActivo => Debaja == null;

    public IReadOnlyList<Renglon> Renglones => _renglones.AsReadOnly();

    public string ObservacionFinal
    {
        get
        {
            var textoObservacion = Observacion?.Texto?.Trim();
            var nombreMotivo = Motivo?.Nombre;
            if (!string.IsNullOrEmpty(nombreMotivo) && !string.IsNullOrEmpty(textoObservacion))
                return $"{nombreMotivo} - {textoObservacion}";
            if (!string.IsNullOrEmpty(nombreMotivo))
                return nombreMotivo;
            if (!string.IsNullOrEmpty(textoObservacion))
                return textoObservacion;
            return string.Empty;
        }
    }

    private EnsamblePos() { }

    public static EnsamblePos Crear(int idBodega, string idUsuario, DateTime fecha, int? idUsuarioMix4 = null)
    {
        if (idBodega <= 0)
            throw new ReglaNegocioException("La bodega debe ser válida.");
        if (string.IsNullOrWhiteSpace(idUsuario))
            throw new ReglaNegocioException("El usuario es requerido.");

        return new EnsamblePos
        {
            IdBodega = idBodega,
            IdUsuario = idUsuario.Trim(),
            IdUsuarioMix4 = idUsuarioMix4,
            Fecha = fecha,
            Estado = EstadoEnsamblePos.Borrador,
            Observacion = Observacion.Vacia
        };
    }

    public void CambiarEncabezado(Motivo? motivo, string? observaciones, BodegaDestino? destino)
    {
        AsegurarBorrador();

        if (destino != null && destino.IdEntidad == IdBodega)
            throw new ReglaNegocioException("La bodega destino debe ser distinta de la cafetería de origen.");

        Motivo = motivo;
        Observacion = Observacion.De(observaciones);
        Destino = destino;
    }

    /// <summary>
    /// Completa el nombre del motivo con el de su tipo de movimiento cuando el ensamble se cargó solo con el id; el nombre
    /// no se persiste, solo sirve para la observación de los movimientos.
    /// </summary>
    public void NombrarMotivo(string nombre)
    {
        if (Motivo is not null && Motivo.Nombre.Length == 0 && !string.IsNullOrWhiteSpace(nombre))
            Motivo = Motivo.ConNombre(nombre);
    }

    public int AgregarRenglon(int idPlatillo, Cantidad cantidad, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config)
    {
        AsegurarBorrador();

        if (cantidad.Valor <= 0)
            throw new ReglaNegocioException("La cantidad debe ser mayor que 0.");

        ReglasRenglon.Validar(idPlatillo, opciones, config);

        var firma = FirmaRenglon.De(idPlatillo, opciones);

        var existente = _renglones.FirstOrDefault(r => r.Firma.Valor == firma.Valor);
        if (existente != null)
        {
            existente.Cantidad = new Cantidad(existente.Cantidad.Valor + cantidad.Valor);
            return existente.IdRenglon;
        }

        var nuevoId = IdEnsamblePos == 0
            ? (_renglones.Count == 0 ? 1 : _renglones.Max(r => r.IdRenglon) + 1)
            : 0;
        var nuevoRenglon = new Renglon(nuevoId, IdEnsamblePos, idPlatillo, cantidad, firma, opciones.ToList());
        _renglones.Add(nuevoRenglon);
        return nuevoId;
    }

    public int EditarRenglon(int idRenglon, Cantidad cantidad, IReadOnlyCollection<OpcionElegida> opciones, ConfiguracionPlatillo config)
    {
        AsegurarBorrador();

        var renglon = _renglones.FirstOrDefault(r => r.IdRenglon == idRenglon)
            ?? throw new ReglaNegocioException($"El renglón {idRenglon} no existe en el ensamble.");

        if (cantidad.Valor <= 0)
            throw new ReglaNegocioException("La cantidad debe ser mayor que 0.");

        ReglasRenglon.Validar(renglon.IdPlatillo, opciones, config);

        var nuevaFirma = FirmaRenglon.De(renglon.IdPlatillo, opciones);

        var existente = _renglones.FirstOrDefault(r => r.IdRenglon != idRenglon && r.Firma.Valor == nuevaFirma.Valor);
        if (existente != null)
        {
            existente.Cantidad = new Cantidad(existente.Cantidad.Valor + cantidad.Valor);
            _renglones.Remove(renglon);
            return existente.IdRenglon;
        }

        renglon.Cantidad = cantidad;
        renglon.Firma = nuevaFirma;
        renglon.ActualizarOpciones(opciones);
        return renglon.IdRenglon;
    }

    public void EliminarRenglon(int idRenglon)
    {
        AsegurarBorrador();

        var renglon = _renglones.FirstOrDefault(r => r.IdRenglon == idRenglon)
            ?? throw new ReglaNegocioException($"El renglón {idRenglon} no existe en el ensamble.");

        _renglones.Remove(renglon);
    }

    public void Eliminar(DateTime fecha, int? idUsuarioMix4)
    {
        if (Debaja != null)
            throw new ReglaNegocioException("El ensamble ya fue eliminado.");
        if (Estado == EstadoEnsamblePos.Completado)
            throw new ReglaNegocioException("El ensamble está completado y no se puede eliminar.");

        AsegurarBorrador();

        Debaja = fecha;
        IdUsuarioBajaMix4 = idUsuarioMix4;
    }

    public IReadOnlyList<ItemSolicitado> ItemsAEnsamblar() =>
        _renglones
            .SelectMany(r => Renglon.ItemsDe(r.IdPlatillo, r.Cantidad, r.Opciones))
            .ToList()
            .AsReadOnly();

    /// <summary>
    /// El ensamble puede aplicarse: está en borrador, tiene al menos un renglón, bodega destino y motivo.
    /// </summary>
    /// <exception cref="ReglaNegocioException">Ya aplicado, sin renglones, sin destino o sin motivo.</exception>
    public void VerificarAplicable()
    {
        if (Debaja != null)
            throw new ReglaNegocioException("El ensamble fue eliminado y no se puede aplicar.");
        if (Estado == EstadoEnsamblePos.Aplicado)
            throw new ReglaNegocioException("El ensamble ya fue aplicado.");
        if (_renglones.Count == 0)
            throw new ReglaNegocioException("El ensamble no tiene renglones para aplicar.");
        if (Destino is null)
            throw new ReglaNegocioException("Debe elegir la bodega destino para aplicar.");
        if (Motivo is null)
            throw new ReglaNegocioException("Debe elegir el motivo para aplicar.");
    }

    /// <summary>
    /// El cálculo permite aplicar: sin faltantes, sin ítems en error
    /// de configuración y con el costo formulado cuadrado contra las materias primas.
    /// </summary>
    /// <exception cref="FaltanteExistenciasException">Hay materias primas sin existencia suficiente.</exception>
    /// <exception cref="ReglaNegocioException">El cálculo no es aplicable por otro motivo; el mensaje trae los motivos.</exception>
    public void VerificarCalculo(ResultadoCalculo calculo)
    {
        if (calculo.Faltantes.Count > 0)
            throw new FaltanteExistenciasException(calculo.Faltantes);
        if (!calculo.EsAplicable)
            throw new ReglaNegocioException(string.Join("; ", calculo.Motivos));
    }

    /// <summary>
    /// El ensamble puede completarse por falta de existencias: es un borrador activo con renglones, destino y motivo.
    /// </summary>
    public void VerificarCompletable()
    {
        if (Debaja != null)
            throw new ReglaNegocioException("El ensamble fue eliminado y no se puede completar.");
        if (Estado == EstadoEnsamblePos.Aplicado)
            throw new ReglaNegocioException("El ensamble ya fue aplicado.");
        if (Estado == EstadoEnsamblePos.Completado)
            throw new ReglaNegocioException("El ensamble ya está completado.");

        VerificarAplicable();
    }

    /// <summary>
    /// Marca el ensamble como completado cuando faltan existencias: asigna al responsable y queda bloqueado para
    /// edición/eliminación hasta que haya existencias suficientes para que el operario lo aplique.
    /// </summary>
    public void Completar(ResultadoCalculo calculo, int? idResponsable, string idUsuario, int? idUsuarioMix4, DateTime fecha)
    {
        VerificarCompletable();
        if (idResponsable is null or <= 0)
            throw new ReglaNegocioException("Debe indicar el responsable para completar.");
        if (!calculo.EsAplicableSinExistencia)
            throw new ReglaNegocioException(string.Join("; ", calculo.MotivosSinExistencia));
        if (calculo.Faltantes.Count == 0)
            throw new ReglaNegocioException("Ya hay existencias suficientes; puede aplicar el ensamble directamente.");

        Estado = EstadoEnsamblePos.Completado;
        IdResponsable = idResponsable;
        IdUsuarioCompletado = idUsuario;
        IdUsuarioMix4Completado = idUsuarioMix4;
        FechaCompletado = fecha;
    }

    /// <summary>
    /// Marca el ensamble como aplicado con la fecha de aplicación, el responsable y los números de los registros que
    /// escribió.
    /// </summary>
    public void Aplicar(
        ResultadoCalculo calculo, MovimientosAplicados movimientos, DateTime fechaAplicado, int? idResponsable,
        string idUsuarioAplico, int? idUsuarioMix4Aplico = null)
    {
        VerificarAplicable();
        VerificarCalculo(calculo);
        if (idResponsable is null)
            throw new ReglaNegocioException("Debe indicar el responsable para aplicar.");

        Estado = EstadoEnsamblePos.Aplicado;
        IdUsuarioAplico = idUsuarioAplico;
        IdUsuarioMix4Aplico = idUsuarioMix4Aplico;
        FechaAplicado = fechaAplicado;
        IdResponsable = idResponsable;

        IdEgreso = movimientos.IdEgreso;
        IdIngreso = movimientos.IdIngreso;
        IdEnsamble = movimientos.IdEnsamble;
        IdRecepcion = movimientos.IdRecepcion;
        IdEntrega = movimientos.IdEntrega;
        IdMovimientoMotivo = movimientos.IdMovimientoMotivo;
        IdTrasladoEgreso = movimientos.IdTrasladoEgreso;
        IdTrasladoIngreso = movimientos.IdTrasladoIngreso;

        AplicadoAutomatico = false;
        FechaProximoIntento = null;
    }

    private void AsegurarBorrador()
    {
        if (Debaja != null)
            throw new ReglaNegocioException("El ensamble fue eliminado y no se puede modificar.");
        if (Estado == EstadoEnsamblePos.Aplicado)
            throw new ReglaNegocioException("El ensamble ya fue aplicado y no se puede modificar.");
        if (Estado == EstadoEnsamblePos.Completado)
            throw new ReglaNegocioException("El ensamble está completado y no se puede modificar.");
    }
}
