using application.Products.Commands;
using FluentValidation;

namespace application.Products.Validators;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(command => command.Name).ProductName();
        RuleFor(command => command.Sku).ProductSku();
        RuleFor(command => command.Price).ProductPrice();
        RuleFor(command => command.Description).ProductDescription();
        RuleFor(command => command.Barcode).ProductBarcode();
        RuleFor(command => command.CategoryId).ProductCategory();
    }
}
