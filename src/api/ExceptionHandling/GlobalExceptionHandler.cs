using domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace api.ExceptionHandling;

/// <summary>
/// Último recurso para las excepciones no controladas (D-12). Los errores esperados no llegan aquí: los casos
/// de uso devuelven <c>Result</c> y el controller los traduce (D-10).
/// <list type="bullet">
/// <item><see cref="DomainException"/> → 400 con el mensaje de la invariante (segunda barrera: los validadores
/// deberían haberla detectado antes).</item>
/// <item>Cualquier otra → 500 genérico, sin el mensaje ni la traza de la excepción.</item>
/// </list>
/// </summary>
/// <remarks>
/// El registro va aquí porque <c>ExceptionHandlerMiddleware</c> no lo hace cuando un
/// <see cref="IExceptionHandler"/> maneja la excepción.
/// </remarks>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var method = httpContext.Request.Method;
        var path = httpContext.Request.Path;

        var problem = exception switch
        {
            // El mensaje de una invariante del dominio es apto para el cliente.
            DomainException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = exception.Message,
            },
            _ => new ProblemDetails { Status = StatusCodes.Status500InternalServerError },
        };

        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Excepción no controlada en {Method} {Path}.", method, path);
        }
        else
        {
            logger.LogWarning(
                exception,
                "Regla de dominio incumplida en {Method} {Path}; la validación previa no la detectó.",
                method,
                path);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;

        // Title, type y traceId los completan los valores por defecto de AddProblemDetails.
        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem,
        });

        // Siempre manejada: si el cliente no acepta JSON, la respuesta sale sin cuerpo, pero el middleware
        // no vuelve a registrar la excepción en el log.
        return true;
    }
}
