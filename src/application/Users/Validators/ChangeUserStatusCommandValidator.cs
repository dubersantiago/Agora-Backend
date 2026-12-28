using application.Users.Commands;
using FluentValidation;

namespace application.Users.Validators;

public sealed class ChangeUserStatusCommandValidator : AbstractValidator<ChangeUserStatusCommand>
{
    public ChangeUserStatusCommandValidator()
    {
        RuleFor(command => command.IsActive)
            .NotNull()
            .WithMessage("El estado es obligatorio.");
    }
}
