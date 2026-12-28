using application.Common;
using application.Users.Commands;
using FluentValidation;

namespace application.Users.UseCases;

public sealed class ChangeUserStatusUseCase(
    IUserAccounts accounts,
    IValidator<ChangeUserStatusCommand> validator)
{
    public async Task<Result> ExecuteAsync(
        ChangeUserStatusCommand command,
        Actor actor,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var isActive = command.IsActive!.Value;

        // El admin no puede desactivarse: se quedaría fuera (BE-03 D-02).
        if (!isActive && command.UserId == actor.Id)
        {
            return Error.Conflict("No puedes desactivar tu propio usuario.");
        }

        return await accounts.SetActiveAsync(command.UserId, isActive, actor, cancellationToken);
    }
}
