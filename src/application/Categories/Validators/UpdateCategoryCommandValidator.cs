using application.Categories.Commands;
using FluentValidation;

namespace application.Categories.Validators;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(command => command.Name).CategoryName();
        RuleFor(command => command.Description).CategoryDescription();
        RuleFor(command => command.IsActive)
            .NotNull()
            .WithMessage("El estado de la categoría es obligatorio.");
    }
}
