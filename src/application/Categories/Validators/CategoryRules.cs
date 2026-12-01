using domain.Categories;
using FluentValidation;

namespace application.Categories.Validators;

/// <summary>
/// Reglas compartidas por los validadores de categorías. Las longitudes se miden después de recortar,
/// igual que en la entidad <see cref="Category"/>.
/// </summary>
internal static class CategoryRules
{
    public static IRuleBuilderOptions<T, string> CategoryName<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty()
            .WithMessage("El nombre de la categoría es obligatorio.")
            // El nombre puede llegar null (falta en el JSON): NotEmpty ya lo reporta, aquí solo se evita el fallo.
            .Must(name => name is null || name.Trim().Length <= Category.NameMaxLength)
            .WithMessage($"El nombre de la categoría no puede superar {Category.NameMaxLength} caracteres.");

    public static IRuleBuilderOptions<T, string?> CategoryDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .Must(description => description is null || description.Trim().Length <= Category.DescriptionMaxLength)
            .WithMessage(
                $"La descripción de la categoría no puede superar {Category.DescriptionMaxLength} caracteres.");
}
