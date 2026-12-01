using application.Categories.Commands;
using FluentValidation;

namespace application.Categories.Validators;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(command => command.Name).CategoryName();
        RuleFor(command => command.Description).CategoryDescription();
    }
}
