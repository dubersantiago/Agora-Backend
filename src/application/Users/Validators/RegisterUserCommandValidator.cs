using application.Users.Commands;
using FluentValidation;

namespace application.Users.Validators;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(command => command.Email).UserEmail();
        RuleFor(command => command.Password)
            .NotEmpty()
            .WithMessage("La contraseña es obligatoria.");
        RuleFor(command => command.FullName).UserFullName();
    }
}
