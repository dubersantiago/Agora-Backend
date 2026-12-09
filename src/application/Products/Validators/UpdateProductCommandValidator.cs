using application.Products.Commands;
using FluentValidation;

namespace application.Products.Validators;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(command => command.Name).ProductName();
        RuleFor(command => command.Sku).ProductSku();
        RuleFor(command => command.Price).ProductPrice();
        RuleFor(command => command.Description).ProductDescription();
        RuleFor(command => command.Barcode).ProductBarcode();
        RuleFor(command => command.CategoryId).ProductCategory();
        RuleFor(command => command.IsActive)
            .NotNull()
            .WithMessage("El estado del producto es obligatorio.");
    }
}
