namespace domain.Common;

/// <summary>
/// Normalización de los textos de las entidades: recorta espacios y valida el largo. Los mensajes se arman como
/// <c>"{label} es obligatorio."</c> y <c>"{label} no puede superar N caracteres."</c>, así que <paramref name="label"/>
/// debe ser una frase completa con artículo (p. ej. "El nombre de la categoría").
/// </summary>
internal static class TextRules
{
    /// <summary>Texto obligatorio: vacío o solo espacios lanza <see cref="DomainException"/>.</summary>
    public static string Required(string? value, int maxLength, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{label} es obligatorio.");
        }

        return Trimmed(value, maxLength, label);
    }

    /// <summary>Texto opcional: vacío o solo espacios se guarda como <c>null</c>.</summary>
    public static string? Optional(string? value, int maxLength, string label) =>
        string.IsNullOrWhiteSpace(value) ? null : Trimmed(value, maxLength, label);

    private static string Trimmed(string value, int maxLength, string label)
    {
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{label} no puede superar {maxLength} caracteres.");
        }

        return trimmed;
    }
}
