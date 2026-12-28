using System.Security.Claims;
using System.Text.Json;
using application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.IdentityModel.JsonWebTokens;

namespace api.Controllers;

/// <summary>Base de los controllers: traduce el <see cref="Error"/> de un caso de uso a ProblemDetails (CAT-001 D-06).</summary>
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Usuario del token, para la bitácora. Nulo si faltan <c>sub</c> o <c>email</c>: un token así no lo emite
    /// esta API.
    /// </summary>
    protected Actor? CurrentActor() =>
        Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
        && User.FindFirstValue(JwtRegisteredClaimNames.Email) is { Length: > 0 } email
            ? new Actor(id, email)
            : null;

    protected ActionResult ToProblem(Error error) => error.Type switch
    {
        // Vía ModelState para que ProblemDetailsFactory complete type y traceId, igual que los 400 de MVC.
        ErrorType.Validation => ValidationProblem(ToModelState(error.ValidationErrors)),
        ErrorType.NotFound => Problem(detail: error.Message, statusCode: StatusCodes.Status404NotFound),
        ErrorType.Conflict => Problem(detail: error.Message, statusCode: StatusCodes.Status409Conflict),
        ErrorType.Unauthorized => Problem(detail: error.Message, statusCode: StatusCodes.Status401Unauthorized),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Tipo de error no soportado."),
    };

    private static ModelStateDictionary ToModelState(IReadOnlyDictionary<string, string[]>? errors)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in errors ?? new Dictionary<string, string[]>())
        {
            foreach (var message in messages)
            {
                // Claves en camelCase como el resto del JSON: "Name" → "name" (CAT-001 D-16).
                modelState.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(field), message);
            }
        }

        return modelState;
    }
}
