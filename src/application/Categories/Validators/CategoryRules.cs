using application.Common;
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
        rule.RequiredText(Category.NameMaxLength, "El nombre de la categoría");

    public static IRuleBuilderOptions<T, string?> CategoryDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.OptionalText(Category.DescriptionMaxLength, "La descripción de la categoría");
}
