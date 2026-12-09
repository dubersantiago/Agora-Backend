using FluentValidation;

namespace application.Common;

/// <summary>
/// Reglas de texto compartidas por los validadores (D-08). Las longitudes se miden después de recortar, igual que
/// la normalización de las entidades de dominio, y los mensajes se arman como <c>"{label} es obligatorio."</c> y
/// <c>"{label} no puede superar N caracteres."</c>: <paramref name="label"/> debe ser una frase completa con
/// artículo (p. ej. "El nombre de la categoría").
/// </summary>
internal static class TextValidationRules
{
    public static IRuleBuilderOptions<T, string> RequiredText<T>(
        this IRuleBuilder<T, string> rule,
        int maxLength,
        string label) =>
        rule
            .NotEmpty()
            .WithMessage($"{label} es obligatorio.")
            // El texto puede llegar null (falta en el JSON): NotEmpty ya lo reporta, aquí solo se evita el fallo.
            .Must(value => value is null || value.Trim().Length <= maxLength)
            .WithMessage($"{label} no puede superar {maxLength} caracteres.");

    public static IRuleBuilderOptions<T, string?> OptionalText<T>(
        this IRuleBuilder<T, string?> rule,
        int maxLength,
        string label) =>
        rule
            .Must(value => value is null || value.Trim().Length <= maxLength)
            .WithMessage($"{label} no puede superar {maxLength} caracteres.");
}
