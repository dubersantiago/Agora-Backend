using application.Common;
using domain.Products;
using FluentValidation;

namespace application.Products.Validators;

/// <summary>
/// Reglas compartidas por los validadores de productos. Repiten las invariantes de <see cref="Product"/> con los
/// mismos mensajes, para que el validador y la entidad digan lo mismo.
/// </summary>
internal static class ProductRules
{
    private const string CategoryRequired = "La categoría del producto es obligatoria.";

    public static IRuleBuilderOptions<T, string> ProductName<T>(this IRuleBuilder<T, string> rule) =>
        rule.RequiredText(Product.NameMaxLength, "El nombre del producto");

    public static IRuleBuilderOptions<T, string> ProductSku<T>(this IRuleBuilder<T, string> rule) =>
        rule.RequiredText(Product.SkuMaxLength, "El SKU del producto");

    public static IRuleBuilderOptions<T, string?> ProductDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.OptionalText(Product.DescriptionMaxLength, "La descripción del producto");

    public static IRuleBuilderOptions<T, string?> ProductBarcode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.OptionalText(Product.BarcodeMaxLength, "El código de barras del producto");

    public static IRuleBuilderOptions<T, decimal?> ProductPrice<T>(this IRuleBuilderInitial<T, decimal?> rule) =>
        rule
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage("El precio del producto es obligatorio.")
            .GreaterThanOrEqualTo(0m)
            .WithMessage("El precio del producto no puede ser negativo.")
            .LessThanOrEqualTo(Product.PriceMax)
            .WithMessage(FormattableString.Invariant($"El precio del producto no puede superar {Product.PriceMax:0.00}."))
            .Must(price => decimal.Round(price!.Value, Product.PriceDecimals) == price)
            .WithMessage($"El precio del producto no puede tener más de {Product.PriceDecimals} decimales.");

    public static IRuleBuilderOptions<T, Guid?> ProductCategory<T>(this IRuleBuilderInitial<T, Guid?> rule) =>
        rule
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithMessage(CategoryRequired)
            .NotEqual(Guid.Empty)
            .WithMessage(CategoryRequired);
}
