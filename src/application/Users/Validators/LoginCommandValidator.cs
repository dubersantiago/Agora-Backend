using application.Users.Commands;
using FluentValidation;

namespace application.Users.Validators;

/// <summary>
/// Solo exige los campos: un email con formato inválido simplemente no coincide con ningún usuario y responde
/// igual que una credencial incorrecta.
/// </summary>
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .WithMessage("El email es obligatorio.");
        RuleFor(command => command.Password)
            .NotEmpty()
            .WithMessage("La contraseña es obligatoria.");
    }
}
