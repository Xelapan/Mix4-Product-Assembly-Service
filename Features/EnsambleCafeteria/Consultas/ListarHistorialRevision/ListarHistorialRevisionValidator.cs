using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarHistorialRevision;

public class ListarHistorialRevisionValidator : AbstractValidator<ListarHistorialRevisionQuery>
{
    private const int LongitudMaximaTexto = 100;

    private static readonly string[] TiposFechaValidos =
    [
        ListarHistorialRevisionQuery.TipoFechaRevision,
        ListarHistorialRevisionQuery.TipoFechaCreacion,
        ListarHistorialRevisionQuery.TipoFechaEnvio,
        ListarHistorialRevisionQuery.TipoFechaAplicacion
    ];

    private static readonly string[] EstadosValidos = ["Aplicado", "Rechazado", "Borrador"];

    public ListarHistorialRevisionValidator()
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
        RuleForEach(x => x.Destinos)
            .GreaterThan(0).WithMessage("Los ids de destino deben ser mayores que 0.");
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
            .Must(v => v!.Trim().Length <= LongitudMaximaTexto)
            .When(x => x.Usuario is not null)
            .WithMessage($"El usuario no puede superar los {LongitudMaximaTexto} caracteres.");

        RuleFor(x => x.UsuarioRevision)
            .Must(v => v!.Trim().Length <= LongitudMaximaTexto)
            .When(x => x.UsuarioRevision is not null)
            .WithMessage($"El usuario de revisión no puede superar los {LongitudMaximaTexto} caracteres.");

        RuleFor(x => x.Responsable)
            .Must(v => v!.Trim().Length <= LongitudMaximaTexto)
            .When(x => x.Responsable is not null)
            .WithMessage($"El responsable no puede superar los {LongitudMaximaTexto} caracteres.");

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
            .Must(v => TiposFechaValidos.Contains(v, StringComparer.OrdinalIgnoreCase))
            .WithMessage("El tipo de fecha debe ser revision, creacion, envio o aplicacion.");

        RuleFor(x => x.OrdenarPor)
            .Must(v => ListarHistorialRevisionQuery.CamposOrden.Contains(v, StringComparer.OrdinalIgnoreCase))
            .When(x => x.OrdenarPor is not null)
            .WithMessage($"ordenarPor debe ser uno de: {string.Join(", ", ListarHistorialRevisionQuery.CamposOrden)}.");
        RuleFor(x => x.Direccion)
            .Must(v => string.Equals(v, "asc", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(v, "desc", StringComparison.OrdinalIgnoreCase))
            .When(x => x.Direccion is not null)
            .WithMessage("La dirección debe ser asc o desc.");

        RuleFor(x => x.Estado)
            .Must(v => EstadosValidos.Contains(v, StringComparer.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrEmpty(x.Estado))
            .WithMessage("El estado debe ser Aplicado, Rechazado o Borrador.");
    }
}
