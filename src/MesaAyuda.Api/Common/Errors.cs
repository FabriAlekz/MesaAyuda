using FluentValidation;
using MesaAyuda.Api.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MesaAyuda.Api.Common;

public sealed class NotFoundException(string message) : Exception(message);
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>Traduce excepciones a ProblemDetails (RFC 7807).</summary>
public sealed class ProblemExceptionHandler(ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            ValidationException => (400, "Datos inválidos"),
            DomainException => (422, "Regla de negocio"),
            NotFoundException => (404, "No encontrado"),
            ForbiddenException => (403, "Prohibido"),
            BadHttpRequestException bad => (bad.StatusCode, "Solicitud inválida"),
            _ => (500, "Error interno")
        };
        if (status == 500) logger.LogError(exception, "Error no controlado");

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status == 500 ? "Ocurrió un error inesperado."
                : exception is ValidationException ? "Revise los campos indicados."
                : exception is BadHttpRequestException ? "El cuerpo de la solicitud no es un JSON válido."
                : exception.Message,
            Instance = http.Request.Path,
        };
        if (exception is ValidationException ve)
            problem.Extensions["errors"] = ve.Errors.GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        http.Response.StatusCode = status;
        await http.Response.WriteAsJsonAsync(problem, ct);
        return true;
    }
}
