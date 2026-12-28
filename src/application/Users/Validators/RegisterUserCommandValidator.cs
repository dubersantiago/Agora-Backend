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
        RuleFor(command => command.Role)
            .Must(role => string.IsNullOrWhiteSpace(role) || role.Trim() is UserRoles.Admin or UserRoles.Cashier)
            .WithMessage($"El rol debe ser {UserRoles.Cashier} o {UserRoles.Admin}.");
    }
}
