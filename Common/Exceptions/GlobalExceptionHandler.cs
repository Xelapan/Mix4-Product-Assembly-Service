using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Common.Exceptions;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, 
        Exception exception, 
        CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray());

            var problemDetails = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Error de validación en los datos enviados.",
                Detail = "Uno o más campos del ensamble no cumplen con el formato requerido."
            };

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
            return true;
        }

        if (exception is FaltanteExistenciasException faltanteException)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Regla de negocio no cumplida",
                Detail = faltanteException.Message
            };
            var unidades = await UnidadesDeLosFaltantesAsync(httpContext, faltanteException, cancellationToken);
            problemDetails.Extensions["faltantes"] = faltanteException.Faltantes
                .Select(f => new
                {
                    idArticulo = f.IdArticulo,
                    nombre = f.Nombre,
                    unidad = unidades.GetValueOrDefault(f.IdArticulo) ?? string.Empty,
                    requerido = f.Requerido.Valor,
                    existencia = f.Existencia.Valor,
                    falta = f.Falta.Valor
                })
                .ToList();

            httpContext.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
            return true;
        }

        if (exception is ReglaNegocioException reglaException)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Regla de negocio no cumplida",
                Detail = reglaException.Message 
            };

            httpContext.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
            return true;
        }

        if (exception is AccesoDenegadoException accesoDenegadoException)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Acceso denegado",
                Detail = accesoDenegadoException.Message
            };

            httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
            return true;
        }

        if (exception is NoEncontradoException noEncontradoException)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Recurso no encontrado",
                Detail = noEncontradoException.Message
            };

            httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
            return true;
        }

        logger.LogError(exception, "Error no controlado al procesar ensamble");
        return false;
    }

    /// <summary>
    /// Unidad por defecto de cada artículo faltante. Es un dato de presentación: si la lectura falla se responde igual el
    /// 422 con la unidad vacía, porque el rechazo por faltantes no debe convertirse en un error del servidor.
    /// </summary>
    private async Task<IReadOnlyDictionary<int, string>> UnidadesDeLosFaltantesAsync(
        HttpContext httpContext, FaltanteExistenciasException excepcion, CancellationToken ct)
    {
        try
        {
            var db = httpContext.RequestServices.GetRequiredService<EnsambleCafDbContext>();
            var ids = excepcion.Faltantes.Select(f => f.IdArticulo).Distinct().ToList();
            return await UnidadesArticulo.NombresAsync(db, ids, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "No se pudieron leer las unidades de los artículos faltantes");
            return new Dictionary<int, string>();
        }
    }
}
