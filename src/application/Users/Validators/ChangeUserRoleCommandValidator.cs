using application.Users.Commands;
using FluentValidation;

namespace application.Users.Validators;

public sealed class ChangeUserRoleCommandValidator : AbstractValidator<ChangeUserRoleCommand>
{
    public ChangeUserRoleCommandValidator()
    {
        RuleFor(command => command.Role)
            .Must(role => role?.Trim() is UserRoles.Admin or UserRoles.Cashier)
            .WithMessage($"El rol debe ser {UserRoles.Cashier} o {UserRoles.Admin}.");
    }
}
