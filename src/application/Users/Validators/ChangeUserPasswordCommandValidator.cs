using application.Users.Commands;
using FluentValidation;

namespace application.Users.Validators;

/// <summary>Solo exige el campo: la política de contraseñas la comprueba Identity.</summary>
public sealed class ChangeUserPasswordCommandValidator : AbstractValidator<ChangeUserPasswordCommand>
{
    public ChangeUserPasswordCommandValidator()
    {
        RuleFor(command => command.Password)
            .NotEmpty()
            .WithMessage("La contraseña es obligatoria.");
    }
}
