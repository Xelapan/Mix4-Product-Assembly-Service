using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarEnsamblesPos;

/// <summary>
/// Validación de forma de los filtros del listado: fechas requeridas y ordenadas, página
/// y tamaño en rango, ids positivos, <c>idUsuarioMix3</c> como Guid, <c>usuario</c> de hasta 100 caracteres sin contar los
/// espacios de los extremos, rangos con mínimo ≤ máximo y estado válido.
/// La pertenencia de las bodegas al usuario no se valida aquí: es de negocio (<c>BodegasConsulta</c>).
/// </summary>
public class ListarEnsamblesPosValidator : AbstractValidator<ListarEnsamblesPosQuery>
{
    private const int LongitudMaximaUsuario = 100;

    public ListarEnsamblesPosValidator()
    {
        RuleFor(x => x.FechaInicio)
            .NotNull().WithMessage("La fecha de inicio es requerida.");
        RuleFor(x => x.FechaFin)
            .NotNull().WithMessage("La fecha fin es requerida.");
        RuleFor(x => x)
            .Must(x => x.FechaInicio!.Value <= x.FechaFin!.Value)
            .When(x => x.FechaInicio.HasValue && x.FechaFin.HasValue)
            .WithName("FechaInicio")
            .WithMessage("La fecha de inicio no puede ser posterior a la fecha fin.");

        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("La página debe ser mayor o igual que 1.");
        RuleFor(x => x.Tamano)
            .InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");

        RuleForEach(x => x.Bodegas)
            .GreaterThan(0).WithMessage("Los ids de bodega deben ser mayores que 0.");
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0).When(x => x.IdEnsamblePos.HasValue).WithMessage("El id del ensamble debe ser mayor que 0.");
        RuleFor(x => x.IdUsuarioMix4)
            .GreaterThan(0).When(x => x.IdUsuarioMix4.HasValue).WithMessage("El id de usuario de Mix4 debe ser mayor que 0.");
        RuleFor(x => x.IdMotivo)
            .GreaterThan(0).When(x => x.IdMotivo.HasValue).WithMessage("El id del motivo debe ser mayor que 0.");
        RuleFor(x => x.IdDestino)
            .GreaterThan(0).When(x => x.IdDestino.HasValue).WithMessage("El id del destino debe ser mayor que 0.");
        RuleFor(x => x.IdMovimiento)
            .GreaterThan(0).When(x => x.IdMovimiento.HasValue).WithMessage("El id del movimiento debe ser mayor que 0.");

        RuleFor(x => x.IdUsuarioMix3)
            .Must(v => Guid.TryParse(v, out _))
            .When(x => !string.IsNullOrEmpty(x.IdUsuarioMix3))
            .WithMessage("El id de usuario de Mix3 debe ser un Guid.");

        RuleFor(x => x.Usuario)
            .Must(v => v!.Trim().Length <= LongitudMaximaUsuario)
            .When(x => x.Usuario is not null)
            .WithMessage($"El usuario no puede superar los {LongitudMaximaUsuario} caracteres.");

        RuleFor(x => x.RenglonesMin)
            .GreaterThanOrEqualTo(0).When(x => x.RenglonesMin.HasValue).WithMessage("El mínimo de renglones no puede ser negativo.");
        RuleFor(x => x.RenglonesMax)
            .GreaterThanOrEqualTo(0).When(x => x.RenglonesMax.HasValue).WithMessage("El máximo de renglones no puede ser negativo.");
        RuleFor(x => x)
            .Must(x => x.RenglonesMin!.Value <= x.RenglonesMax!.Value)
            .When(x => x.RenglonesMin.HasValue && x.RenglonesMax.HasValue)
            .WithName("RenglonesMin")
            .WithMessage("El mínimo de renglones no puede ser mayor que el máximo.");

        RuleFor(x => x.CostoMin)
            .GreaterThanOrEqualTo(0).When(x => x.CostoMin.HasValue).WithMessage("El costo mínimo no puede ser negativo.");
        RuleFor(x => x.CostoMax)
            .GreaterThanOrEqualTo(0).When(x => x.CostoMax.HasValue).WithMessage("El costo máximo no puede ser negativo.");
        RuleFor(x => x)
            .Must(x => x.CostoMin!.Value <= x.CostoMax!.Value)
            .When(x => x.CostoMin.HasValue && x.CostoMax.HasValue)
            .WithName("CostoMin")
            .WithMessage("El costo mínimo no puede ser mayor que el máximo.");

        RuleFor(x => x.TipoFecha)
            .Must(v => string.Equals(v, ListarEnsamblesPosQuery.TipoFechaCreacion, StringComparison.OrdinalIgnoreCase)
                       || string.Equals(v, ListarEnsamblesPosQuery.TipoFechaAplicacion, StringComparison.OrdinalIgnoreCase))
            .WithMessage("El tipo de fecha debe ser creacion o aplicacion.");

        RuleFor(x => x.Responsable)
            .Must(v => v!.Trim().Length <= LongitudMaximaUsuario)
            .When(x => x.Responsable is not null)
            .WithMessage($"El responsable no puede superar los {LongitudMaximaUsuario} caracteres.");

        RuleFor(x => x.OrdenarPor)
            .Must(v => ListarEnsamblesPosQuery.CamposOrden.Contains(v, StringComparer.OrdinalIgnoreCase))
            .When(x => x.OrdenarPor is not null)
            .WithMessage($"ordenarPor debe ser uno de: {string.Join(", ", ListarEnsamblesPosQuery.CamposOrden)}.");
        RuleFor(x => x.Direccion)
            .Must(v => string.Equals(v, "asc", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(v, "desc", StringComparison.OrdinalIgnoreCase))
            .When(x => x.Direccion is not null)
            .WithMessage("La dirección debe ser asc o desc.");

        RuleFor(x => x.Estado)
            .Must(v => Enum.TryParse<Domain.EnsamblePos.EstadoEnsamblePos>(v, ignoreCase: true, out var e)
                       && Enum.IsDefined(e) && !int.TryParse(v, out _))
            .When(x => !string.IsNullOrEmpty(x.Estado))
            .WithMessage("El estado debe ser Borrador, Completado o Aplicado.");

        RuleFor(x => x.EstadoRevision)
            .Must(v => Enum.TryParse<Domain.EnsamblePos.EstadoRevision>(v, ignoreCase: true, out var e)
                       && Enum.IsDefined(e) && !int.TryParse(v, out _))
            .When(x => !string.IsNullOrEmpty(x.EstadoRevision))
            .WithMessage("El estado de revisión debe ser Pendiente, Aceptado, Rechazado o Leido.");
    }
}
