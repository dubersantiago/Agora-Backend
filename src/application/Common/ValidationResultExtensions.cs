using FluentValidation.Results;

namespace application.Common;

internal static class ValidationResultExtensions
{
    /// <summary>Convierte los fallos de FluentValidation en un <see cref="Error"/> de validación agrupado por campo.</summary>
    public static Error ToError(this ValidationResult validation) =>
        Error.Validation(validation.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray()));
}
