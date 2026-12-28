using application.Common;
using application.Users.Commands;
using FluentValidation;

namespace application.Users.UseCases;

public sealed class ChangeUserRoleUseCase(
    IUserAccounts accounts,
    IValidator<ChangeUserRoleCommand> validator)
{
    public async Task<Result> ExecuteAsync(
        ChangeUserRoleCommand command,
        Actor actor,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var role = command.Role!.Trim();

        // Quien llega aquí es admin: ponerse otro rol le quitaría el acceso (BE-03 D-02).
        if (role != UserRoles.Admin && command.UserId == actor.Id)
        {
            return Error.Conflict("No puedes cambiar tu propio rol.");
        }

        return await accounts.SetRoleAsync(command.UserId, role, actor, cancellationToken);
    }
}
