using application.Common;
using application.Users.Commands;
using application.Users.Dtos;
using FluentValidation;

namespace application.Users.UseCases;

public sealed class RegisterUserUseCase(
    IUserAccounts accounts,
    IValidator<RegisterUserCommand> validator)
{
    public async Task<Result<UserResponse>> ExecuteAsync(
        RegisterUserCommand command,
        Actor actor,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        // La contraseña se usa tal cual: los espacios forman parte de ella.
        var fullName = string.IsNullOrWhiteSpace(command.FullName) ? null : command.FullName.Trim();

        var role = string.IsNullOrWhiteSpace(command.Role) ? UserRoles.Cashier : command.Role.Trim();

        return await accounts.CreateAsync(
            command.Email.Trim(), command.Password, fullName, role, actor, cancellationToken);
    }
}
