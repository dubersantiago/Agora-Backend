using application.Common;
using application.Users.Commands;
using FluentValidation;

namespace application.Users.UseCases;

public sealed class ChangeUserPasswordUseCase(
    IUserAccounts accounts,
    IValidator<ChangeUserPasswordCommand> validator)
{
    public async Task<Result> ExecuteAsync(
        ChangeUserPasswordCommand command,
        Actor actor,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        // La contraseña se usa tal cual: los espacios forman parte de ella.
        return await accounts.SetPasswordAsync(command.UserId, command.Password!, actor, cancellationToken);
    }
}
